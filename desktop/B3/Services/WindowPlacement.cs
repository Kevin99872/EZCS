using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;

namespace B3.Services;

/// <summary>一個螢幕可使用的範圍 (像素，不含工作列) 與縮放比例</summary>
public readonly record struct ScreenArea(PixelRect WorkingArea, double Scaling);

/// <summary>
/// 視窗位置 (像素)、大小 (與縮放無關的單位) 與是否最大化
/// 最大化時仍記錄一般狀態的位置與大小，取消最大化才能回到原樣
/// </summary>
public sealed record WindowPlacement(int X, int Y, double Width, double Height, bool IsMaximized)
{
    private const double TitleHeight = 32;
    private const double MinVisibleTitle = 120;

    /// <summary>
    /// 依目前的螢幕調整成一定看得到、拖得動的位置；沒有可用的紀錄時回傳 null，由系統決定位置
    /// 原本的螢幕已拔除、解析度變小或縮放改變時，移到最接近的螢幕並縮到放得下
    /// </summary>
    public static WindowPlacement? Fit(WindowPlacement? saved, IReadOnlyList<ScreenArea> screens, Size minimum)
    {
        if (saved == null || screens.Count == 0 || !IsReasonable(saved.Width) || !IsReasonable(saved.Height)
            || Math.Abs((long)saved.X) > 100_000 || Math.Abs((long)saved.Y) > 100_000)
        {
            return null;
        }

        var screen = screens.MaxBy(s => Overlap(saved, s));
        var isOffScreen = Overlap(saved, screen) == 0;
        if (isOffScreen)
        {
            screen = screens.MinBy(s => Distance(saved, s));
        }

        var area = screen.WorkingArea;
        var width = Math.Clamp(saved.Width, minimum.Width, Math.Max(minimum.Width, area.Width / screen.Scaling));
        var height = Math.Clamp(saved.Height, minimum.Height, Math.Max(minimum.Height, area.Height / screen.Scaling));
        var fitted = saved with { Width = width, Height = height };
        if (!isOffScreen && fitted.IsTitleReachable(screens))
        {
            return fitted;
        }

        var maxX = Math.Max(area.X, area.Right - (int)Math.Ceiling(width * screen.Scaling));
        var maxY = Math.Max(area.Y, area.Bottom - (int)Math.Ceiling((height + TitleHeight) * screen.Scaling));
        return fitted with { X = Math.Clamp(saved.X, area.X, maxX), Y = Math.Clamp(saved.Y, area.Y, maxY) };
    }

    /// <summary>標題列有足夠寬度落在某個螢幕內，使用者才能把視窗拖回來</summary>
    private bool IsTitleReachable(IReadOnlyList<ScreenArea> screens) => screens.Any(s =>
    {
        var title = new PixelRect(X, Y, (int)(Width * s.Scaling), (int)(TitleHeight * s.Scaling)).Intersect(s.WorkingArea);
        return title.Width >= MinVisibleTitle * s.Scaling && title.Height >= TitleHeight * s.Scaling / 2;
    });

    private static bool IsReasonable(double length) => double.IsFinite(length) && length is >= 100 and <= 50_000;

    private static PixelRect BoundsOn(WindowPlacement p, ScreenArea s) =>
        new(p.X, p.Y, (int)(p.Width * s.Scaling), (int)(p.Height * s.Scaling));

    private static double Overlap(WindowPlacement p, ScreenArea s)
    {
        var overlap = BoundsOn(p, s).Intersect(s.WorkingArea);
        return overlap.Width > 0 && overlap.Height > 0 ? (double)overlap.Width * overlap.Height : 0;
    }

    private static double Distance(WindowPlacement p, ScreenArea s)
    {
        var a = BoundsOn(p, s).Center;
        var b = s.WorkingArea.Center;
        return Math.Pow(a.X - (double)b.X, 2) + Math.Pow(a.Y - (double)b.Y, 2);
    }
}
