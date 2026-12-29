using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace B3.Docking;

/// <summary>面板落點：併入分頁，或放在目標的某一側</summary>
public enum DockZone
{
    Center,
    Left,
    Right,
    Top,
    Bottom
}

/// <summary>版面樹的節點；Weight 是在同一個分割內的大小比例</summary>
public abstract class DockNode
{
    public DockSplit? Parent { get; internal set; }

    public double Weight { get; set; } = 1;
}

/// <summary>水平 (左右並排) 或垂直 (上下堆疊) 的分割</summary>
public sealed class DockSplit : DockNode
{
    public bool IsHorizontal { get; init; }

    public List<DockNode> Children { get; } = new();

    internal void Insert(int index, DockNode node)
    {
        node.Parent = this;
        Children.Insert(index, node);
    }
}

/// <summary>一組面板：只有一個時是單獨的面板，多個時以分頁切換</summary>
public sealed class DockGroup : DockNode
{
    public List<string> Panes { get; } = new();

    public string Active { get; set; } = string.Empty;

    public bool IsCollapsed { get; set; }
}

/// <summary>
/// 一個頁面的面板版面 (純資料，不含任何控制項)
/// 關閉的面板仍留在樹上，重新開啟時會回到原位
///
/// 文字格式同時用於 XAML 的預設版面與 layout.json：
///   h(5:problem,7:v(3:editor|files@1,2:output_))
///   h / v = 左右 / 上下分割，數字 = 比例，| = 分頁，@n = 目前分頁，_ = 已收合，! = 已關閉
/// 連結: DockHost (畫面) / LayoutStore (存檔)
/// </summary>
public sealed class DockLayout
{
    private const int MaxDepth = 24;
    private const int MaxLength = 4000;

    private readonly HashSet<string> _closed = new();
    private readonly HashSet<string> _unavailable = new();

    private DockLayout(DockNode root)
    {
        Root = root;
    }

    public DockNode Root { get; private set; }

    // ==================== 查詢 ====================

    public IEnumerable<DockGroup> Groups => GroupsOf(Root);

    public IEnumerable<string> Panes => Groups.SelectMany(g => g.Panes);

    public DockGroup? Find(string pane) => Groups.FirstOrDefault(g => g.Panes.Contains(pane));

    public bool IsClosed(string pane) => _closed.Contains(pane);

    /// <summary>目前是否該出現在畫面上 (沒有被關閉，且頁面目前提供這個面板)</summary>
    public bool IsShown(string pane) => !_closed.Contains(pane) && !_unavailable.Contains(pane);

    public bool IsShown(DockNode node) => node switch
    {
        DockGroup group => group.Panes.Any(IsShown),
        DockSplit split => split.Children.Any(IsShown),
        _ => false
    };

    public IEnumerable<string> ShownPanes(DockGroup group) => group.Panes.Where(IsShown);

    /// <summary>群組目前顯示的面板；記錄的分頁被關閉時改用第一個可顯示的</summary>
    public string? ActivePane(DockGroup group) =>
        group.Panes.Contains(group.Active) && IsShown(group.Active) ? group.Active : ShownPanes(group).FirstOrDefault();

    /// <summary>
    /// 群組是否真的以收合狀態顯示。同一個分割內至少要有一個展開，
    /// 否則會留下整片空白，因此全部都標記收合時最後一個仍會展開
    /// </summary>
    public bool IsCollapsed(DockGroup group)
    {
        if (!group.IsCollapsed || group.Parent == null)
        {
            return false;
        }

        var shown = group.Parent.Children.Where(IsShown).ToList();
        return shown.Any(n => n is not DockGroup { IsCollapsed: true }) || shown.LastOrDefault() != group;
    }

    /// <summary>收合後同一個分割內還有其他展開的內容才可以收合</summary>
    public bool CanCollapse(DockGroup group) =>
        group.Parent != null && group.Parent.Children.Any(n => n != group && IsShown(n) && !(n is DockGroup g && IsCollapsed(g)));

    // ==================== 操作 ====================

    /// <summary>頁面暫時不提供某個面板 (例如還沒選題目時的編輯器)；不會存檔</summary>
    public void SetAvailable(string pane, bool available)
    {
        if (available)
        {
            _unavailable.Remove(pane);
        }
        else
        {
            _unavailable.Add(pane);
        }
    }

    public void SetClosed(string pane, bool closed)
    {
        if (closed)
        {
            _closed.Add(pane);
        }
        else if (Find(pane) is { } group)
        {
            _closed.Remove(pane);
            Activate(pane, group);
        }
    }

    /// <summary>切換到面板所在的分頁，已收合時一併展開</summary>
    public void Activate(string pane)
    {
        if (Find(pane) is { } group)
        {
            Activate(pane, group);
        }
    }

    public void SetCollapsed(DockGroup group, bool collapsed)
    {
        if (collapsed && !CanCollapse(group))
        {
            return;
        }

        // 先把「因為全部收合而被迫展開」的狀態寫實，否則展開另一個群組時它會突然縮起來
        foreach (var sibling in group.Parent?.Children.OfType<DockGroup>().Where(IsShown).ToList() ?? new())
        {
            sibling.IsCollapsed = IsCollapsed(sibling);
        }

        group.IsCollapsed = collapsed;
    }

    /// <summary>把面板移到目標群組：Center 為併入分頁 (index 為插入位置)，其他為放在該側</summary>
    public bool Move(string pane, DockGroup target, DockZone zone, int index = -1)
    {
        var source = Find(pane);
        if (source == null || (source == target && zone != DockZone.Center && ShownPanes(source).Count() < 2))
        {
            return false;
        }

        if (zone == DockZone.Center)
        {
            // 插入位置以目前的分頁順序計算；從同一組的前面移走時要往前補一格
            var from = target.Panes.IndexOf(pane);
            index = index < 0 || index > target.Panes.Count ? target.Panes.Count : index;
            if (from >= 0 && from < index)
            {
                index--;
            }

            if (from >= 0 && from == index)
            {
                return false;
            }

            source.Panes.Remove(pane);
            target.Panes.Insert(index, pane);
            Activate(pane, target);
        }
        else
        {
            source.Panes.Remove(pane);
            target.IsCollapsed = false;
            InsertBeside(target, NewGroup(pane), zone, 0.5);
        }

        Normalize();
        return true;
    }

    /// <summary>把面板移到整個版面的某一側</summary>
    public bool MoveToEdge(string pane, DockZone zone)
    {
        var source = Find(pane);
        if (source == null || zone == DockZone.Center || Panes.Count(IsShown) < 2)
        {
            return false;
        }

        source.Panes.Remove(pane);
        var node = NewGroup(pane);
        if (Root is DockSplit root && root.IsHorizontal == IsHorizontal(zone))
        {
            node.Weight = root.Children.Where(IsShown).Sum(c => c.Weight) * 0.4;
            root.Insert(IsBefore(zone) ? 0 : root.Children.Count, node);
        }
        else
        {
            InsertBeside(Root, node, zone, 0.3);
        }

        Normalize();
        return true;
    }

    /// <summary>兩個面板互換位置，大小與分頁配置不變</summary>
    public bool Swap(string first, string second)
    {
        var a = Find(first);
        var b = Find(second);
        if (a == null || b == null || first == second)
        {
            return false;
        }

        var ia = a.Panes.IndexOf(first);
        var ib = b.Panes.IndexOf(second);
        var firstActive = ActivePane(a) == first;
        var secondActive = ActivePane(b) == second;
        a.Panes[ia] = second;
        b.Panes[ib] = first;
        if (a != b)
        {
            a.Active = firstActive ? second : a.Active;
            b.Active = secondActive ? first : b.Active;
        }

        return true;
    }

    /// <summary>
    /// 對齊程式目前擁有的面板 (以預設版面為準)：移除已不存在的，
    /// 新增的放在預設版面中相鄰的面板旁邊
    /// </summary>
    public void Reconcile(DockLayout defaults)
    {
        var known = defaults.Panes.ToList();
        foreach (var group in Groups.ToList())
        {
            group.Panes.RemoveAll(p => !known.Contains(p));
        }

        _closed.IntersectWith(known);
        for (var i = 0; i < known.Count; i++)
        {
            if (Find(known[i]) != null)
            {
                continue;
            }

            var neighbor = known.Take(i).Reverse().Concat(known.Skip(i + 1)).FirstOrDefault(p => Find(p) != null);
            if (neighbor == null)
            {
                // 存檔裡一個認得的面板都沒有
                Root = Parse(defaults.ToString()).Root;
                _closed.Clear();
                return;
            }

            var target = Find(neighbor)!;
            var (together, horizontal) = defaults.Relation(neighbor, known[i]);
            if (together)
            {
                target.Panes.Add(known[i]);
            }
            else
            {
                var after = known.IndexOf(neighbor) < i;
                var zone = horizontal ? (after ? DockZone.Right : DockZone.Left) : after ? DockZone.Bottom : DockZone.Top;
                InsertBeside(target, NewGroup(known[i]), zone, 0.4);
            }
        }

        Normalize();
    }

    // ==================== 文字格式 ====================

    /// <summary>解析文字格式；內容不合法時擲出 FormatException</summary>
    public static DockLayout Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > MaxLength)
        {
            throw new FormatException("版面內容是空的或過長");
        }

        var closed = new HashSet<string>();
        var seen = new HashSet<string>();
        var position = 0;
        var root = ReadNode(text, ref position, 0, closed, seen);
        if (position != text.Length)
        {
            throw new FormatException($"版面內容在第 {position} 個字元後有多餘的文字");
        }

        var layout = new DockLayout(root);
        layout._closed.UnionWith(closed);
        layout.Normalize();
        return layout;
    }

    public override string ToString()
    {
        var builder = new StringBuilder();
        Write(builder, Root);
        return builder.ToString();
    }

    private void Write(StringBuilder builder, DockNode node)
    {
        if (node is DockSplit split)
        {
            // 比例換算成百分比再寫出，反覆搬移後也不會越來越小而失去精度
            // 四捨五入的誤差併入最大的一項，總和固定為 100，存檔再讀回時比例才不會逐次漂移
            var total = split.Children.Sum(c => c.Weight);
            var percents = split.Children.Select(c => Math.Max(0.01m, Math.Round((decimal)(c.Weight / total * 100), 2))).ToArray();
            percents[Array.IndexOf(percents, percents.Max())] += 100 - percents.Sum();
            builder.Append(split.IsHorizontal ? "h(" : "v(");
            for (var i = 0; i < split.Children.Count; i++)
            {
                builder.Append(i > 0 ? "," : string.Empty)
                    .Append(percents[i].ToString("0.##", CultureInfo.InvariantCulture)).Append(':');
                Write(builder, split.Children[i]);
            }

            builder.Append(')');
        }
        else if (node is DockGroup group)
        {
            builder.AppendJoin('|', group.Panes.Select(p => (_closed.Contains(p) ? "!" : string.Empty) + p));
            var active = group.Panes.IndexOf(group.Active);
            builder.Append(active > 0 ? "@" + active.ToString(CultureInfo.InvariantCulture) : string.Empty)
                .Append(group.IsCollapsed ? "_" : string.Empty);
        }
    }

    private static DockNode ReadNode(string text, ref int position, int depth, HashSet<string> closed, HashSet<string> seen)
    {
        if (depth > MaxDepth)
        {
            throw new FormatException("版面層數過多");
        }

        if (position + 1 < text.Length && text[position] is 'h' or 'v' && text[position + 1] == '(')
        {
            var split = new DockSplit { IsHorizontal = text[position] == 'h' };
            position++;
            do
            {
                position++;
                var number = ReadWhile(text, ref position, c => char.IsAsciiDigit(c) || c == '.');
                if (!double.TryParse(number, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var weight)
                    || !double.IsFinite(weight) || weight <= 0 || weight > 1e6)
                {
                    throw new FormatException($"版面比例不正確: {number}");
                }

                Expect(text, ref position, ':');
                var child = ReadNode(text, ref position, depth + 1, closed, seen);
                child.Weight = weight;
                split.Insert(split.Children.Count, child);
            }
            while (position < text.Length && text[position] == ',');

            Expect(text, ref position, ')');
            return split;
        }

        var group = new DockGroup();
        while (true)
        {
            var isClosed = position < text.Length && text[position] == '!';
            position += isClosed ? 1 : 0;
            var pane = ReadWhile(text, ref position, c => char.IsAsciiLetterOrDigit(c) || c == '-');
            if (pane.Length == 0 || !seen.Add(pane))
            {
                throw new FormatException($"面板名稱是空的或重複: {pane}");
            }

            group.Panes.Add(pane);
            if (isClosed)
            {
                closed.Add(pane);
            }

            if (position >= text.Length || text[position] != '|')
            {
                break;
            }

            position++;
        }

        group.Active = group.Panes[0];
        if (position < text.Length && text[position] == '@')
        {
            position++;
            if (!int.TryParse(ReadWhile(text, ref position, char.IsAsciiDigit), NumberStyles.None, CultureInfo.InvariantCulture, out var active)
                || active >= group.Panes.Count)
            {
                throw new FormatException("目前分頁不正確");
            }

            group.Active = group.Panes[active];
        }

        if (position < text.Length && text[position] == '_')
        {
            position++;
            group.IsCollapsed = true;
        }

        return group;
    }

    private static string ReadWhile(string text, ref int position, Func<char, bool> accept)
    {
        var start = position;
        while (position < text.Length && accept(text[position]))
        {
            position++;
        }

        return text[start..position];
    }

    private static void Expect(string text, ref int position, char expected)
    {
        if (position >= text.Length || text[position] != expected)
        {
            throw new FormatException($"版面內容在第 {position} 個字元處應為 {expected}");
        }

        position++;
    }

    // ==================== 內部 ====================

    private static void Activate(string pane, DockGroup group)
    {
        group.Active = pane;
        group.IsCollapsed = false;
    }

    private static DockGroup NewGroup(string pane) => new() { Panes = { pane }, Active = pane };

    private static bool IsHorizontal(DockZone zone) => zone is DockZone.Left or DockZone.Right;

    private static bool IsBefore(DockZone zone) => zone is DockZone.Left or DockZone.Top;

    private static IEnumerable<DockGroup> GroupsOf(DockNode node) => node switch
    {
        DockGroup group => new[] { group },
        DockSplit split => split.Children.SelectMany(GroupsOf),
        _ => Array.Empty<DockGroup>()
    };

    /// <summary>在目標旁邊插入節點，share 是新節點分走目標空間的比例</summary>
    private void InsertBeside(DockNode target, DockNode node, DockZone zone, double share)
    {
        if (target.Parent is { } parent && parent.IsHorizontal == IsHorizontal(zone))
        {
            node.Weight = target.Weight * share;
            target.Weight *= 1 - share;
            parent.Insert(parent.Children.IndexOf(target) + (IsBefore(zone) ? 0 : 1), node);
            return;
        }

        var split = new DockSplit { IsHorizontal = IsHorizontal(zone), Weight = target.Weight };
        Replace(target, split);
        target.Weight = 1 - share;
        node.Weight = share;
        split.Insert(0, target);
        split.Insert(IsBefore(zone) ? 0 : 1, node);
    }

    private void Replace(DockNode old, DockNode replacement)
    {
        replacement.Parent = old.Parent;
        if (old.Parent == null)
        {
            Root = replacement;
        }
        else
        {
            old.Parent.Children[old.Parent.Children.IndexOf(old)] = replacement;
        }
    }

    /// <summary>兩個面板在這個版面中的關係：同一組分頁，或由水平 / 垂直分割隔開</summary>
    private (bool Together, bool Horizontal) Relation(string first, string second)
    {
        var a = Find(first)!;
        if (a.Panes.Contains(second))
        {
            return (true, false);
        }

        var split = a.Parent!;
        while (!GroupsOf(split).Any(g => g.Panes.Contains(second)))
        {
            split = split.Parent!;
        }

        return (false, split.IsHorizontal);
    }

    /// <summary>移除空的群組、拆掉只剩一個項目的分割、合併同方向的巢狀分割</summary>
    private void Normalize() => Root = Simplify(Root) ?? Root;

    private static DockNode? Simplify(DockNode node)
    {
        if (node is not DockSplit split)
        {
            return node is DockGroup { Panes.Count: 0 } ? null : node;
        }

        var children = new List<DockNode>();
        foreach (var child in split.Children)
        {
            var simplified = Simplify(child);
            if (simplified is DockSplit nested && nested.IsHorizontal == split.IsHorizontal)
            {
                var total = nested.Children.Sum(c => c.Weight);
                foreach (var inner in nested.Children)
                {
                    inner.Weight *= nested.Weight / total;
                    children.Add(inner);
                }
            }
            else if (simplified != null)
            {
                children.Add(simplified);
            }
        }

        if (children.Count < 2)
        {
            if (children.Count == 0)
            {
                return null;
            }

            children[0].Weight = split.Weight;
            children[0].Parent = null;
            return children[0];
        }

        split.Children.Clear();
        split.Parent = null;
        foreach (var child in children)
        {
            split.Insert(split.Children.Count, child);
        }

        return split;
    }
}
