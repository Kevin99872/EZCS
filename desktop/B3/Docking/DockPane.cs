using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Metadata;

namespace B3.Docking;

/// <summary>
/// DockHost 裡的一個面板：標題 (顯示在分頁上)、標題列右側的操作區、內容
/// 面板永遠是 DockHost 的子項目，搬移時只改變位置，因此內容的游標、捲動位置、復原紀錄都不會遺失
/// </summary>
public class DockPane : Control
{
    public static readonly StyledProperty<string> TitleProperty =
        AvaloniaProperty.Register<DockPane, string>(nameof(Title), string.Empty);

    /// <summary>頁面目前是否提供這個面板 (例如還沒選題目時不顯示編輯器)；與使用者關閉面板無關，也不會存檔</summary>
    public static readonly StyledProperty<bool> IsAvailableProperty =
        AvaloniaProperty.Register<DockPane, bool>(nameof(IsAvailable), true);

    private Control? _child;
    private Control? _actions;

    /// <summary>版面存檔使用的識別名稱 (英文、數字與 -)，發佈後不可更改</summary>
    public string Id { get; set; } = string.Empty;

    public string Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public bool IsAvailable
    {
        get => GetValue(IsAvailableProperty);
        set => SetValue(IsAvailableProperty, value);
    }

    /// <summary>可調整到的最小寬度 / 高度 (高度含標題列)</summary>
    public double MinPaneWidth { get; set; } = 150;

    public double MinPaneHeight { get; set; } = 110;

    /// <summary>內容與面板邊緣的距離</summary>
    public Thickness Padding { get; set; } = new(12, 0, 12, 12);

    [Content]
    public Control? Child
    {
        get => _child;
        set => Replace(ref _child, value);
    }

    /// <summary>標題列右側的操作 (按鈕、狀態文字)</summary>
    public Control? Actions
    {
        get => _actions;
        set => Replace(ref _actions, value);
    }

    /// <summary>標題列右側保留給收合按鈕的寬度</summary>
    internal double HeaderReserve { get; set; }

    /// <summary>操作區實際佔用的寬度，由 DockHost 告訴標題列不要把分頁畫到這裡</summary>
    internal double ActionsWidth => _actions?.DesiredSize.Width ?? 0;

    protected override Size MeasureOverride(Size availableSize)
    {
        // 至少留 44px 給標題，操作區放不下時由它自己裁切
        _actions?.Measure(new Size(Math.Max(0, availableSize.Width - HeaderReserve - 44), DockArranger.HeaderSize));
        _child?.Measure(new Size(
            Math.Max(0, availableSize.Width - Padding.Left - Padding.Right),
            Math.Max(0, availableSize.Height - DockArranger.HeaderSize - Padding.Top - Padding.Bottom)));
        // 操作區寬度改變時 (例如狀態文字變長) 期望大小跟著變，DockHost 才會重新分配分頁列的空間
        return new Size(ActionsWidth, 0);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_actions != null)
        {
            var width = _actions.DesiredSize.Width;
            _actions.Arrange(new Rect(Math.Max(0, finalSize.Width - HeaderReserve - width), 0, width, DockArranger.HeaderSize));
        }

        _child?.Arrange(new Rect(Padding.Left, DockArranger.HeaderSize + Padding.Top,
            Math.Max(0, finalSize.Width - Padding.Left - Padding.Right),
            Math.Max(0, finalSize.Height - DockArranger.HeaderSize - Padding.Top - Padding.Bottom)));
        return finalSize;
    }

    private void Replace(ref Control? field, Control? value)
    {
        if (field != null)
        {
            VisualChildren.Remove(field);
            LogicalChildren.Remove(field);
        }

        field = value;
        if (value != null)
        {
            LogicalChildren.Add(value);
            VisualChildren.Add(value);
        }

        InvalidateMeasure();
    }
}
