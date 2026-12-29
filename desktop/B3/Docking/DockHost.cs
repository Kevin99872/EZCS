using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using B3.Localization;
using B3.Services;

namespace B3.Docking;

/// <summary>
/// 可自由排列的面板容器：拖拉標題搬移、合併成分頁、互換，拖拉分隔線調整大小，收合、關閉與還原
///
/// 面板 (DockPane) 從頭到尾都是這個容器的子項目，外框與分頁列另外畫在底下；
/// 搬移只改變排列位置，不會把內容從畫面上拆下再裝回去，所以編輯器與執行中的工作不受影響
/// 連結: DockLayout (版面資料) / DockArranger (位置計算) / LayoutStore (存檔)
/// </summary>
public class DockHost : Panel
{
    private const double DragThreshold = 6;
    private const double EdgeBand = 14;

    private readonly Dictionary<string, DockPane> _panes = new();
    private readonly List<DockGroupView> _groups = new();
    private readonly List<Border> _splitters = new();
    private readonly Border _preview = new() { Classes = { "dock-preview" }, IsVisible = false, IsHitTestVisible = false, ZIndex = 10 };
    private readonly Border _ghost;
    private readonly TextBlock _ghostText = new() { Classes = { "dock-title" } };
    private readonly Control _empty;

    private DockLayout _layout = null!;
    private DockArranger _arranger = null!;
    private DragState? _drag;
    private bool _isReady;

    public DockHost()
    {
        ClipToBounds = false;
        _ghost = new Border
        {
            Classes = { "dock-ghost" }, Child = _ghostText, IsVisible = false, IsHitTestVisible = false, ZIndex = 11,
            HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top
        };
        _empty = BuildEmptyHint();
    }

    /// <summary>存檔使用的頁面名稱，發佈後不可更改</summary>
    public string LayoutKey { get; set; } = string.Empty;

    /// <summary>預設版面，格式見 DockLayout；必須列出這一頁的所有面板</summary>
    public string DefaultLayout { get; set; } = string.Empty;

    /// <summary>目前的版面 (唯讀用途；修改請用下方的操作)</summary>
    public DockLayout Layout => _layout;

    public IEnumerable<DockPane> Panes => _panes.Values;

    internal IReadOnlyList<DockGroupView> GroupViews => _groups;

    internal IReadOnlyList<Border> Splitters => _splitters;

    internal DockArranger Arranger => _arranger;

    // ==================== 建立 ====================

    public override void EndInit()
    {
        base.EndInit();
        if (_isReady || DefaultLayout.Length == 0)
        {
            return;
        }

        foreach (var pane in Children.OfType<DockPane>())
        {
            pane.ZIndex = 1;
            _panes.Add(pane.Id, pane);
        }

        var defaults = DockLayout.Parse(DefaultLayout);
        if (!defaults.Panes.ToHashSet().SetEquals(_panes.Keys))
        {
            throw new InvalidOperationException($"{LayoutKey} 的預設版面與頁面上的面板不一致");
        }

        Children.Add(_empty);
        Children.Add(_preview);
        Children.Add(_ghost);
        _layout = LayoutStore.Current.LoadPage(LayoutKey, defaults);
        _isReady = true;
        Rebuild();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        LayoutStore.Current.PagesReset += OnPagesReset;
        foreach (var pane in _panes.Values)
        {
            pane.PropertyChanged += OnPanePropertyChanged;
        }

        // 掛上畫面前繫結可能已經改過 IsAvailable
        Rebuild();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        EndDrag();
        LayoutStore.Current.PagesReset -= OnPagesReset;
        foreach (var pane in _panes.Values)
        {
            pane.PropertyChanged -= OnPanePropertyChanged;
        }

        base.OnDetachedFromVisualTree(e);
    }

    private void OnPanePropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == DockPane.IsAvailableProperty)
        {
            Rebuild();
        }
    }

    private void OnPagesReset()
    {
        _layout = DockLayout.Parse(DefaultLayout);
        Rebuild();
    }

    // ==================== 操作 (選單、拖拉與測試共用) ====================

    public void MovePane(string pane, DockGroup target, DockZone zone, int index = -1) => Change(_layout.Move(pane, target, zone, index));

    public void MovePaneToEdge(string pane, DockZone zone) => Change(_layout.MoveToEdge(pane, zone));

    public void SwapPanes(string first, string second) => Change(_layout.Swap(first, second));

    public void SetPaneOpen(string pane, bool open)
    {
        _layout.SetClosed(pane, !open);
        Change(true);
    }

    public void ActivatePane(string pane)
    {
        if (_layout.Find(pane) is { } group && (_layout.ActivePane(group) != pane || _layout.IsCollapsed(group)))
        {
            _layout.Activate(pane);
            Change(true);
        }
    }

    public void SetCollapsed(DockGroup group, bool collapsed)
    {
        _layout.SetCollapsed(group, collapsed);
        Change(true);
    }

    public void ResetLayout()
    {
        _layout = DockLayout.Parse(DefaultLayout);
        Change(true);
    }

    private void Change(bool changed)
    {
        if (changed)
        {
            Rebuild();
            Save();
        }
    }

    private void Save() => LayoutStore.Current.SavePage(LayoutKey, _layout, DockLayout.Parse(DefaultLayout));

    // ==================== 外框、分頁列、分隔線 ====================

    /// <summary>依版面重新建立外框與分隔線；面板本身只切換顯示與否</summary>
    private void Rebuild()
    {
        if (!_isReady)
        {
            return;
        }

        EndDrag();
        var focusedTab = (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as DockTab)?.Pane;
        Children.RemoveAll(_groups);
        Children.RemoveAll(_splitters);
        _groups.Clear();
        _splitters.Clear();

        foreach (var pane in _panes.Values)
        {
            _layout.SetAvailable(pane.Id, pane.IsAvailable);
        }

        var visible = new HashSet<string>();
        foreach (var group in _layout.Groups.Where(_layout.IsShown))
        {
            var isCollapsed = _layout.IsCollapsed(group);
            var active = _layout.ActivePane(group)!;
            var tabs = _layout.ShownPanes(group).Select(id => CreateTab(id, id == active)).ToList();
            var view = new DockGroupView(group, tabs, isCollapsed, _layout.CanCollapse(group),
                isCollapsed && group.Parent!.IsHorizontal, () => SetCollapsed(group, !isCollapsed));
            view.ContextRequested += (_, e) => ShowMenu(view, _panes[active], e);
            _groups.Add(view);
            Children.Add(view);
            if (!isCollapsed)
            {
                visible.Add(active);
                _panes[active].HeaderReserve = view.HasToggle ? DockGroupView.ToggleWidth : 12;
            }
        }

        foreach (var pane in _panes.Values)
        {
            pane.IsVisible = visible.Contains(pane.Id);
        }

        // 分隔線的數量與方向只跟結構有關，與大小無關
        Calculate(Bounds.Size);
        for (var i = 0; i < _arranger.Gaps.Count; i++)
        {
            _splitters.Add(CreateSplitter(i));
        }

        Children.AddRange(_splitters);
        _empty.IsVisible = _groups.Count == 0;
        InvalidateMeasure();
        InvalidateArrange();
        if (focusedTab != null)
        {
            // 用鍵盤操作分頁後焦點留在原本的分頁上
            _groups.SelectMany(g => g.Tabs).FirstOrDefault(t => t.Pane == focusedTab)?.Focus();
        }
    }

    private DockTab CreateTab(string id, bool isActive)
    {
        var tab = new DockTab(_panes[id], isActive, () => SetPaneOpen(id, false));
        tab.PointerPressed += OnTabPressed;
        tab.PointerMoved += OnTabMoved;
        tab.PointerReleased += OnTabReleased;
        tab.PointerCaptureLost += (_, _) => EndDrag();
        tab.ContextRequested += (_, e) => ShowMenu(tab, tab.Pane, e);
        tab.KeyDown += (_, e) =>
        {
            if (e.Key is Key.Enter or Key.Space && e.KeyModifiers == KeyModifiers.None)
            {
                e.Handled = true;
                ActivatePane(id);
            }
        };
        return tab;
    }

    private Control BuildEmptyHint()
    {
        var text = new TextBlock { Classes = { "muted" }, HorizontalAlignment = HorizontalAlignment.Center, TextWrapping = TextWrapping.Wrap };
        text.Bind(TextBlock.TextProperty, DockGroupView.Localized("DockAllClosed"));
        var button = new Button { Classes = { "primary" }, HorizontalAlignment = HorizontalAlignment.Center };
        button.Bind(ContentControl.ContentProperty, DockGroupView.Localized("DockReset"));
        button.Click += (_, _) => ResetLayout();
        return new StackPanel
        {
            Spacing = 12, IsVisible = false,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            Children = { text, button }
        };
    }

    // ==================== 排列 ====================

    protected override Size MeasureOverride(Size availableSize)
    {
        var size = new Size(
            double.IsFinite(availableSize.Width) ? availableSize.Width : 800,
            double.IsFinite(availableSize.Height) ? availableSize.Height : 500);
        if (_isReady)
        {
            Calculate(size);
            foreach (var view in _groups)
            {
                var bounds = _arranger.Groups[view.Group];
                if (_layout.ActivePane(view.Group) is { } active && _panes[active] is { IsVisible: true } pane)
                {
                    pane.Measure(bounds.Size);
                    view.ActionsWidth = pane.ActionsWidth;
                }

                view.Measure(bounds.Size);
            }
        }

        foreach (var child in Children.Where(c => c is not DockPane && c is not DockGroupView))
        {
            child.Measure(size);
        }

        return size;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (!_isReady)
        {
            return finalSize;
        }

        Calculate(finalSize);
        foreach (var view in _groups)
        {
            var bounds = _arranger.Groups[view.Group];
            view.Arrange(bounds);
            if (_layout.ActivePane(view.Group) is { } active && _panes[active].IsVisible)
            {
                _panes[active].Arrange(bounds);
            }
        }

        for (var i = 0; i < _splitters.Count; i++)
        {
            _splitters[i].Arrange(_arranger.Gaps[i].Bounds);
        }

        _empty.Arrange(new Rect(finalSize));
        _preview.Arrange(_drag?.Target?.Preview ?? default);
        _ghost.Arrange(new Rect(finalSize));
        return finalSize;
    }

    private void Calculate(Size size)
    {
        _arranger = new DockArranger(_layout, id => new Size(_panes[id].MinPaneWidth, _panes[id].MinPaneHeight), size);
    }

    // ==================== 分隔線 ====================

    private Border CreateSplitter(int index)
    {
        var isColumn = _arranger.Gaps[index].Split.IsHorizontal;
        var splitter = new Border
        {
            Classes = { "dock-splitter", isColumn ? "column" : "row" },
            Child = new Border(),
            Focusable = true,
            ZIndex = 2,
            Cursor = new Cursor(isColumn ? StandardCursorType.SizeWestEast : StandardCursorType.SizeNorthSouth)
        };
        splitter.Bind(Avalonia.Automation.AutomationProperties.NameProperty, DockGroupView.Localized("DockSplitter"));

        Point? start = null;
        DockArranger? origin = null;
        double Along(Point p) => isColumn ? p.X : p.Y;

        splitter.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                return;
            }

            e.Handled = true;
            if (e.ClickCount == 2)
            {
                Resize(_arranger, index, (_arranger.Lengths[_arranger.Gaps[index].After] - _arranger.Lengths[_arranger.Gaps[index].Before]) / 2);
                Save();
                return;
            }

            start = e.GetPosition(this);
            origin = _arranger;
            e.Pointer.Capture(splitter);
            splitter.Classes.Add("dragging");
        };
        splitter.PointerMoved += (_, e) =>
        {
            if (start is { } from && origin != null)
            {
                // 每次都從按下時的長度計算，拖過頭再拖回來時不會累積誤差
                Resize(origin, index, Along(e.GetPosition(this)) - Along(from));
            }
        };
        splitter.PointerCaptureLost += (_, _) => Finish();
        splitter.PointerReleased += (_, e) =>
        {
            e.Pointer.Capture(null);
            Finish();
        };
        splitter.KeyDown += (_, e) =>
        {
            var step = e.Key == (isColumn ? Key.Left : Key.Up) ? -16 : e.Key == (isColumn ? Key.Right : Key.Down) ? 16 : 0;
            if (step != 0)
            {
                e.Handled = true;
                Resize(_arranger, index, step);
                Save();
            }
        };
        return splitter;

        void Finish()
        {
            splitter.Classes.Remove("dragging");
            if (start != null)
            {
                start = null;
                origin = null;
                Save();
            }
        }
    }

    private void Resize(DockArranger from, int index, double delta)
    {
        from.Resize(from.Gaps[index], delta);
        InvalidateMeasure();
        InvalidateArrange();
    }

    // ==================== 拖拉分頁 ====================

    /// <summary>落點；Swap 不為 null 時與該面板互換</summary>
    internal sealed record DropTarget(DockGroup? Group, DockZone Zone, int Index, string? Swap, Rect Preview);

    private sealed class DragState
    {
        public required DockTab Tab { get; init; }
        public required Point Start { get; init; }
        public required IPointer Pointer { get; init; }
        public Point Position { get; set; }
        public bool IsMoving { get; set; }
        public DropTarget? Target { get; set; }
        public TopLevel? Window { get; set; }
    }

    private void OnTabPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not DockTab tab || !e.GetCurrentPoint(tab).Properties.IsLeftButtonPressed)
        {
            return;
        }

        var position = e.GetPosition(this);
        _drag = new DragState { Tab = tab, Start = position, Position = position, Pointer = e.Pointer };
        e.Pointer.Capture(tab);
        e.Handled = true;
    }

    private void OnTabMoved(object? sender, PointerEventArgs e)
    {
        if (_drag == null || _drag.Tab != sender)
        {
            return;
        }

        _drag.Position = e.GetPosition(this);
        var distance = _drag.Position - _drag.Start;
        if (!_drag.IsMoving)
        {
            if (Math.Abs(distance.X) < DragThreshold && Math.Abs(distance.Y) < DragThreshold)
            {
                return;
            }

            _drag.IsMoving = true;
            _drag.Tab.Classes.Add("dragging");
            _drag.Tab.Cursor = new Cursor(StandardCursorType.DragMove);
            _drag.Window = TopLevel.GetTopLevel(this);
            _drag.Window?.AddHandler(KeyDownEvent, OnDragKey, RoutingStrategies.Tunnel);
            _drag.Window?.AddHandler(KeyUpEvent, OnDragKey, RoutingStrategies.Tunnel);
            ZIndex = 1;
        }

        UpdateDrag(e.KeyModifiers.HasFlag(KeyModifiers.Shift));
    }

    private void OnDragKey(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            EndDrag();
        }
        else if (e.Key is Key.LeftShift or Key.RightShift)
        {
            UpdateDrag(e.RoutedEvent == KeyDownEvent);
        }
    }

    private void UpdateDrag(bool swap)
    {
        if (_drag == null)
        {
            return;
        }

        var target = FindDropTarget(_drag.Position, _drag.Tab.Pane.Id, swap);
        _drag.Target = target;
        _preview.IsVisible = target != null;
        _ghost.IsVisible = true;
        _ghostText.Text = string.Format(LocalizationService.T(target?.Swap != null ? "DockGhostSwapFmt"
            : target is { Zone: DockZone.Center, Group: not null } ? "DockGhostMergeFmt" : "DockGhostFmt"), _drag.Tab.Pane.Title);
        // 靠近右側或下方時往回縮，名牌才不會超出畫面
        _ghost.Measure(Bounds.Size);
        _ghost.RenderTransform = new TranslateTransform(
            Math.Clamp(_drag.Position.X + 14, 0, Math.Max(0, Bounds.Width - _ghost.DesiredSize.Width)),
            Math.Clamp(_drag.Position.Y + 16, 0, Math.Max(0, Bounds.Height - _ghost.DesiredSize.Height)));
        InvalidateArrange();
    }

    private void OnTabReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_drag == null || _drag.Tab != sender)
        {
            return;
        }

        var drag = _drag;
        EndDrag();
        var pane = drag.Tab.Pane.Id;
        if (!drag.IsMoving)
        {
            ActivatePane(pane);
        }
        else if (drag.Target is { } target)
        {
            if (target.Swap != null)
            {
                SwapPanes(pane, target.Swap);
            }
            else if (target.Group == null)
            {
                MovePaneToEdge(pane, target.Zone);
            }
            else
            {
                MovePane(pane, target.Group, target.Zone, target.Index);
            }
        }
    }

    private void EndDrag()
    {
        if (_drag is not { } drag)
        {
            return;
        }

        // 先清掉狀態：釋放滑鼠會再觸發 PointerCaptureLost 回到這裡
        _drag = null;
        drag.Window?.RemoveHandler(KeyDownEvent, OnDragKey);
        drag.Window?.RemoveHandler(KeyUpEvent, OnDragKey);
        drag.Tab.Classes.Remove("dragging");
        drag.Tab.Cursor = null;
        drag.Pointer.Capture(null);
        ZIndex = 0;
        _preview.IsVisible = false;
        _ghost.IsVisible = false;
    }

    /// <summary>依滑鼠位置決定落點：版面外緣、分頁列上的插入點、面板四邊或中央</summary>
    internal DropTarget? FindDropTarget(Point point, string pane, bool swap)
    {
        var area = new Rect(Bounds.Size);
        if (!area.Contains(point))
        {
            return null;
        }

        // 滑鼠在面板之間的間距上時算在相鄰的面板
        var source = _layout.Find(pane)!;
        var view = _groups.FirstOrDefault(g => g.Bounds.Inflate(DockArranger.Gap / 2).Contains(point));
        var isOnHeader = view != null && point.Y >= view.Bounds.Y + EdgeBand / 2 && point.Y < view.Bounds.Y + DockArranger.HeaderSize;
        // 標題列上優先插入分頁，否則最左邊的分頁前面永遠放不進去
        if (_groups.Count > 1 && !swap && !isOnHeader && EdgeAt(point, area) is { } edge)
        {
            return new DropTarget(null, edge, -1, null, Side(area, edge, 0.3));
        }

        if (view == null)
        {
            return null;
        }

        var group = view.Group;
        var bounds = view.Bounds;
        if (swap)
        {
            var other = view.Tabs.FirstOrDefault(t => TabBounds(t).Contains(point))?.Pane.Id ?? _layout.ActivePane(group);
            return other == null || other == pane ? null : new DropTarget(group, DockZone.Center, -1, other, bounds);
        }

        if (_layout.IsCollapsed(group))
        {
            return group == source ? null : new DropTarget(group, DockZone.Center, -1, null, bounds);
        }

        if (point.Y < bounds.Y + DockArranger.HeaderSize)
        {
            var next = view.Tabs.FirstOrDefault(t => point.X < TabBounds(t).Center.X);
            var x = next != null ? TabBounds(next).X : TabBounds(view.Tabs[^1]).Right;
            return new DropTarget(group, DockZone.Center, next != null ? group.Panes.IndexOf(next.Pane.Id) : group.Panes.Count, null,
                new Rect(x - 2, bounds.Y + 5, 4, DockArranger.HeaderSize - 10));
        }

        var relative = new Point((point.X - bounds.X) / bounds.Width, (point.Y - bounds.Y) / bounds.Height);
        var (zone, distance) = new[]
        {
            (DockZone.Left, relative.X), (DockZone.Right, 1 - relative.X), (DockZone.Top, relative.Y), (DockZone.Bottom, 1 - relative.Y)
        }.MinBy(z => z.Item2);
        if (distance >= 0.28)
        {
            return group == source ? null : new DropTarget(group, DockZone.Center, -1, null, bounds);
        }

        return group == source && view.Tabs.Count < 2 ? null : new DropTarget(group, zone, -1, null, Side(bounds, zone, 0.5));
    }

    private Rect TabBounds(DockTab tab) =>
        tab.TransformToVisual(this) is { } matrix ? new Rect(tab.Bounds.Size).TransformToAABB(matrix) : default;

    private static DockZone? EdgeAt(Point p, Rect area) =>
        p.X < EdgeBand ? DockZone.Left
        : p.X > area.Width - EdgeBand ? DockZone.Right
        : p.Y > area.Height - EdgeBand ? DockZone.Bottom
        : p.Y < EdgeBand / 2 ? DockZone.Top
        : null;

    private static Rect Side(Rect r, DockZone zone, double share) => zone switch
    {
        DockZone.Left => r.WithWidth(Math.Round(r.Width * share)),
        DockZone.Right => new Rect(r.Right - Math.Round(r.Width * share), r.Y, Math.Round(r.Width * share), r.Height),
        DockZone.Top => r.WithHeight(Math.Round(r.Height * share)),
        DockZone.Bottom => new Rect(r.X, r.Bottom - Math.Round(r.Height * share), r.Width, Math.Round(r.Height * share)),
        _ => r
    };

    // ==================== 選單 (不用拖拉也能完成所有操作) ====================

    private void ShowMenu(Control owner, DockPane pane, ContextRequestedEventArgs e)
    {
        if (e.Handled)
        {
            return;
        }

        e.Handled = true;
        EndDrag();
        var flyout = new MenuFlyout { ItemsSource = BuildPaneMenu(pane) };
        if (e.TryGetPosition(owner, out _))
        {
            flyout.ShowAt(owner, true);
        }
        else
        {
            flyout.ShowAt(owner);
        }
    }

    internal List<Control> BuildPaneMenu(DockPane pane)
    {
        var group = _layout.Find(pane.Id)!;
        var others = _layout.Panes.Where(p => p != pane.Id && _layout.IsShown(p)).ToList();
        var isCollapsed = _layout.IsCollapsed(group);
        var items = new List<Control>
        {
            Item("DockClose", () => SetPaneOpen(pane.Id, false)),
            Item(isCollapsed ? "DockExpand" : "DockCollapse", () => SetCollapsed(group, !isCollapsed), isCollapsed || _layout.CanCollapse(group)),
            new Separator(),
            Submenu("DockMoveTo", others.Count > 0 ? new[]
            {
                Item("DockLeft", () => MovePaneToEdge(pane.Id, DockZone.Left)),
                Item("DockRight", () => MovePaneToEdge(pane.Id, DockZone.Right)),
                Item("DockTop", () => MovePaneToEdge(pane.Id, DockZone.Top)),
                Item("DockBottom", () => MovePaneToEdge(pane.Id, DockZone.Bottom))
            } : Array.Empty<MenuItem>()),
            Submenu("DockMergeWith", others.Where(p => !group.Panes.Contains(p))
                .Select(p => PaneItem(p, () => MovePane(pane.Id, _layout.Find(p)!, DockZone.Center)))),
            Submenu("DockSwapWith", others.Select(p => PaneItem(p, () => SwapPanes(pane.Id, p)))),
            new Separator()
        };
        items.AddRange(BuildLayoutMenu());
        return items;
    }

    /// <summary>面板顯示 / 隱藏清單與還原，供分頁右鍵選單與側欄的「版面」選單使用</summary>
    internal IEnumerable<Control> BuildLayoutMenu()
    {
        foreach (var pane in _panes.Values.Where(p => p.IsAvailable))
        {
            var isOpen = !_layout.IsClosed(pane.Id);
            var item = PaneItem(pane.Id, () => SetPaneOpen(pane.Id, !isOpen));
            item.ToggleType = MenuItemToggleType.CheckBox;
            item.IsChecked = isOpen;
            yield return item;
        }

        yield return new Separator();
        yield return Item("DockReset", ResetLayout);
    }

    internal static MenuItem Item(string textKey, Action click, bool isEnabled = true)
    {
        var item = new MenuItem { Header = LocalizationService.T(textKey), IsEnabled = isEnabled };
        item.Click += (_, _) => click();
        return item;
    }

    private MenuItem PaneItem(string pane, Action click)
    {
        var item = new MenuItem { Header = _panes[pane].Title };
        item.Click += (_, _) => click();
        return item;
    }

    private static MenuItem Submenu(string textKey, IEnumerable<MenuItem> items)
    {
        var list = items.ToList();
        return new MenuItem { Header = LocalizationService.T(textKey), ItemsSource = list, IsEnabled = list.Count > 0 };
    }
}
