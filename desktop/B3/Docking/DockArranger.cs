using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;

namespace B3.Docking;

/// <summary>兩個相鄰項目之間的分隔線；Before / After 為拖曳時要調整的節點</summary>
public sealed record DockGap(DockSplit Split, DockNode Before, DockNode After, Rect Bounds);

/// <summary>
/// 把版面樹換算成每個群組的位置 (純計算)
/// 空間足夠時保證每個面板不小於最小尺寸；視窗太小時依最小尺寸等比例縮小，不會有面板消失
/// </summary>
public sealed class DockArranger
{
    /// <summary>面板之間的間距，也是分隔線的寬度</summary>
    public const double Gap = 12;

    /// <summary>標題列高度，也是收合後的厚度</summary>
    public const double HeaderSize = 40;

    private readonly DockLayout _layout;
    private readonly Func<string, Size> _minSize;

    public DockArranger(DockLayout layout, Func<string, Size> minSize, Size size)
    {
        _layout = layout;
        _minSize = minSize;
        if (layout.IsShown(layout.Root))
        {
            Place(layout.Root, new Rect(size));
        }
    }

    public Dictionary<DockGroup, Rect> Groups { get; } = new();

    public List<DockGap> Gaps { get; } = new();

    /// <summary>各節點在所屬分割方向上的長度</summary>
    public Dictionary<DockNode, double> Lengths { get; } = new();

    public double MinLength(DockNode node, bool horizontal)
    {
        if (node is DockGroup group)
        {
            var sizes = _layout.ShownPanes(group).Select(_minSize).ToList();
            return sizes.Count == 0 ? 0 : sizes.Max(s => horizontal ? s.Width : s.Height);
        }

        var split = (DockSplit)node;
        var children = split.Children.Where(_layout.IsShown).ToList();
        return split.IsHorizontal == horizontal
            ? children.Sum(c => IsCollapsed(c) ? HeaderSize : MinLength(c, horizontal)) + Gap * (children.Count - 1)
            : children.Max(c => IsCollapsed(c) ? HeaderSize : MinLength(c, horizontal));
    }

    private bool IsCollapsed(DockNode node) => node is DockGroup group && _layout.IsCollapsed(group);

    private void Place(DockNode node, Rect bounds)
    {
        if (node is DockGroup group)
        {
            Groups[group] = bounds;
            return;
        }

        var split = (DockSplit)node;
        var children = split.Children.Where(_layout.IsShown).ToList();
        var horizontal = split.IsHorizontal;
        var expanded = children.Where(c => !IsCollapsed(c)).ToList();
        var available = (horizontal ? bounds.Width : bounds.Height)
                        - Gap * (children.Count - 1) - HeaderSize * (children.Count - expanded.Count);
        var lengths = Distribute(Math.Max(0, available), expanded.Select(c => c.Weight).ToArray(),
            expanded.Select(c => MinLength(c, horizontal)).ToArray());
        var end = 0.0;
        for (var i = 0; i < expanded.Count; i++)
        {
            // 邊界取整數，否則版面自動對齊像素時，相鄰面板會各自進位而差一個像素
            var start = Math.Round(end);
            end += lengths[i];
            Lengths[expanded[i]] = (i == expanded.Count - 1 ? Math.Max(0, available) : Math.Round(end)) - start;
        }

        var offset = horizontal ? bounds.X : bounds.Y;
        for (var i = 0; i < children.Count; i++)
        {
            var length = Lengths.GetValueOrDefault(children[i], HeaderSize);
            Place(children[i], horizontal
                ? new Rect(offset, bounds.Y, length, bounds.Height)
                : new Rect(bounds.X, offset, bounds.Width, length));
            offset += length;

            // 收合的項目大小固定，分隔線改為調整兩側最近的展開項目；其中一側全部收合時不提供
            var before = children.Take(i + 1).LastOrDefault(expanded.Contains);
            var after = children.Skip(i + 1).FirstOrDefault(expanded.Contains);
            if (i < children.Count - 1 && before != null && after != null)
            {
                Gaps.Add(new DockGap(split, before, after, horizontal
                    ? new Rect(offset, bounds.Y, Gap, bounds.Height)
                    : new Rect(bounds.X, offset, bounds.Width, Gap)));
            }

            offset += Gap;
        }
    }

    /// <summary>依比例分配長度，低於最小值的先固定在最小值，其餘再依比例分配剩下的空間</summary>
    public static double[] Distribute(double available, double[] weights, double[] minimums)
    {
        var result = new double[weights.Length];
        var totalMinimum = minimums.Sum();
        if (totalMinimum >= available)
        {
            return minimums.Select(m => totalMinimum > 0 ? available * m / totalMinimum : available / weights.Length).ToArray();
        }

        var open = Enumerable.Range(0, weights.Length).ToList();
        while (open.Count > 0)
        {
            var total = open.Sum(i => weights[i]);
            var pinned = open.Where(i => available * weights[i] / total < minimums[i]).ToList();
            if (pinned.Count == 0)
            {
                open.ForEach(i => result[i] = available * weights[i] / total);
                break;
            }

            foreach (var i in pinned)
            {
                result[i] = minimums[i];
                open.Remove(i);
            }

            available -= pinned.Sum(i => minimums[i]);
        }

        return result;
    }

    /// <summary>把分隔線移動 delta，兩側都不會小於最小尺寸；結果寫回比例</summary>
    public void Resize(DockGap gap, double delta)
    {
        var horizontal = gap.Split.IsHorizontal;
        var before = Lengths[gap.Before];
        var after = Lengths[gap.After];
        // 視窗太小、目前已低於最小尺寸時，至少不讓它再變小
        var minBefore = Math.Min(before, MinLength(gap.Before, horizontal));
        var minAfter = Math.Min(after, MinLength(gap.After, horizontal));
        delta = Math.Clamp(delta, minBefore - before, after - minAfter);

        // 所有展開項目都以實際長度換算比例，避免其他面板因最小尺寸限制而跟著移動；總和不變，收合與關閉的項目不受影響
        var expanded = gap.Split.Children.Where(Lengths.ContainsKey).ToList();
        var scale = expanded.Sum(c => c.Weight) / Math.Max(1, expanded.Sum(c => Lengths[c]));
        foreach (var node in expanded)
        {
            var length = Lengths[node] + (node == gap.Before ? delta : node == gap.After ? -delta : 0);
            node.Weight = Math.Max(1, length) * scale;
        }
    }
}
