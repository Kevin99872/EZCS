using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using B3.Localization;

namespace B3.Docking;

/// <summary>分頁標籤：點選切換、拖拉搬移、右鍵選單、滑鼠移入時出現關閉按鈕；鍵盤 Enter / 空白鍵切換</summary>
public sealed class DockTab : Border
{
    private const double CloseWidth = 24;

    private readonly Button _close;

    public DockTab(DockPane pane, bool isActive, Action close)
    {
        Pane = pane;
        Classes.Add("dock-tab");
        Classes.Set("active", isActive);
        Focusable = true;

        var title = new TextBlock { Classes = { "dock-title" }, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
        title[!TextBlock.TextProperty] = pane[!DockPane.TitleProperty];
        this[!AutomationProperties.NameProperty] = pane[!DockPane.TitleProperty];
        title.Bind(ToolTip.TipProperty, DockGroupView.Localized("DockTabTip"));

        _close = DockGroupView.IconButton("M4 3 8 7l4-4 1 1-4 4 4 4-1 1-4-4-4 4-1-1 4-4-4-4z", "DockClose", close);
        _close.Classes.Add("dock-close");
        Child = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            Children = { title, _close }
        };
        Grid.SetColumn(_close, 1);
    }

    /// <summary>空間不足時不留關閉按鈕的位置，讓標題多顯示幾個字；仍可從右鍵選單或「版面」選單關閉</summary>
    public bool IsTight
    {
        get => !_close.IsVisible;
        set => _close.IsVisible = !value;
    }

    /// <summary>不受空間限制時需要的寬度 (以最近一次測量為準)</summary>
    public double NaturalWidth => DesiredSize.Width + (IsTight ? CloseWidth : 0);

    public DockPane Pane { get; }

    /// <summary>樣式以 Border.dock-tab 選取</summary>
    protected override Type StyleKeyOverride => typeof(Border);
}

/// <summary>分頁列：空間不足時每個分頁一起縮短，文字以省略號結尾</summary>
internal sealed class DockTabStrip : Panel
{
    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var child in Children)
        {
            child.Measure(new Size(double.PositiveInfinity, availableSize.Height));
        }

        var tabs = Children.Cast<DockTab>().ToList();
        var isTight = tabs.Sum(t => t.NaturalWidth) > availableSize.Width;
        foreach (var tab in tabs)
        {
            tab.IsTight = isTight;
            tab.Measure(new Size(isTight ? availableSize.Width / tabs.Count : double.PositiveInfinity, availableSize.Height));
        }

        return new Size(Math.Min(tabs.Sum(t => t.DesiredSize.Width), availableSize.Width), DockArranger.HeaderSize);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var x = 0.0;
        foreach (var child in Children)
        {
            child.Arrange(new Rect(x, 0, child.DesiredSize.Width, finalSize.Height));
            x += child.DesiredSize.Width;
        }

        return finalSize;
    }
}

/// <summary>一組面板的外框與標題列；面板內容由 DockHost 疊在上面，不放在這裡</summary>
public sealed class DockGroupView : Border
{
    /// <summary>收合按鈕佔用的寬度</summary>
    public const double ToggleWidth = 38;

    private readonly Grid _header;

    public DockGroupView(DockGroup group, IEnumerable<DockTab> tabs, bool isCollapsed, bool canCollapse, bool isVertical, Action toggle)
    {
        Group = group;
        Classes.Add("dock-group");

        var strip = new DockTabStrip();
        strip.Children.AddRange(tabs);
        Classes.Set("tabbed", strip.Children.Count > 1);
        Tabs = strip.Children.Cast<DockTab>().ToList();

        _header = new Grid
        {
            Height = DockArranger.HeaderSize,
            VerticalAlignment = VerticalAlignment.Top,
            ColumnDefinitions = new ColumnDefinitions(isVertical ? "Auto,*" : "*,Auto"),
            Children = { strip }
        };
        Grid.SetColumn(strip, isVertical ? 1 : 0);
        if (canCollapse || isCollapsed)
        {
            // 展開時箭頭朝下，收合時朝右；直立窄條的標題列整個順時針轉 90 度，朝上的箭頭看起來就是朝右
            var button = IconButton(!isCollapsed ? "M3 6l5 5 5-5-1.2-1.2L8 8.6 4.2 4.8z"
                    : isVertical ? "M3 10l5-5 5 5-1.2 1.2L8 7.4l-3.8 3.8z" : "M6 3l5 5-5 5-1.2-1.2L8.6 8 4.8 4.2z",
                isCollapsed ? "DockExpand" : "DockCollapse", toggle);
            button.Margin = isVertical ? new Thickness(8, 0, 0, 0) : new Thickness(0, 0, 8, 0);
            Grid.SetColumn(button, isVertical ? 0 : 1);
            _header.Children.Add(button);
            HasToggle = true;
        }

        if (isVertical)
        {
            // 次像素反鋸齒只適用於水平文字，旋轉後會出現彩色邊緣
            RenderOptions.SetTextRenderingMode(_header, TextRenderingMode.Antialias);
        }

        Child = isVertical
            ? new LayoutTransformControl { LayoutTransform = new RotateTransform(90), Child = _header }
            : _header;
        IsVertical = isVertical;
    }

    /// <summary>樣式以 Border.dock-group 選取</summary>
    protected override Type StyleKeyOverride => typeof(Border);

    public DockGroup Group { get; }

    public IReadOnlyList<DockTab> Tabs { get; }

    /// <summary>左右並排時收合：標題列轉成直立的窄條</summary>
    public bool IsVertical { get; }

    public bool HasToggle { get; }

    /// <summary>右側留給面板操作區的寬度</summary>
    public double ActionsWidth
    {
        set => _header.ColumnSpacing = value;
    }

    internal static Button IconButton(string data, string textKey, Action click)
    {
        var button = new Button
        {
            Classes = { "icon", "dock-icon" },
            Focusable = false,
            VerticalAlignment = VerticalAlignment.Center,
            Content = new Path { Data = Geometry.Parse(data) }
        };
        button.Bind(ToolTip.TipProperty, Localized(textKey));
        button.Bind(AutomationProperties.NameProperty, Localized(textKey));
        button.Click += (_, _) => click();
        return button;
    }

    internal static Binding Localized(string key) => new($"[{key}]") { Source = LocalizationService.Instance, Mode = BindingMode.OneWay };
}
