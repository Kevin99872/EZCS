using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using B3.Docking;
using B3.Localization;
using B3.Services;
using B3.ViewModels;

namespace B3.Views;

/// <summary>
/// 主視窗 - 依主題切換視窗毛玻璃 (系統 Acrylic / Mica 模糊，由 Windows 合成，幾乎不佔程式效能)
/// 與側欄寬度動畫 (線性，減少動畫時關閉)；並記住視窗位置、側欄位置與寬度，提供版面選單
/// 連結: ThemeService.Changed / MainWindowViewModel.SidebarWidth / LayoutStore
/// </summary>
public partial class MainWindow : Window
{
    private static readonly WindowTransparencyLevel[] GlassLevels =
    {
        WindowTransparencyLevel.AcrylicBlur,
        WindowTransparencyLevel.Mica,
        WindowTransparencyLevel.Blur
    };

    private static readonly WindowTransparencyLevel[] OpaqueLevels = { WindowTransparencyLevel.None };

    private const double SidebarMargin = 12;

    private bool _isTrackingPlacement;
    private Point? _sidebarDragStart;
    private bool _isDraggingSidebar;
    private bool _isResizingSidebar;

    public MainWindow()
    {
        InitializeComponent();
        SizeChanged += OnSizeChanged;
        RestorePlacement();
        PositionChanged += (_, _) => TrackPlacement();
        ThemeService.Changed += ApplyThemeEffects;
        AddHandler(KeyDownEvent, OnShortcutKeyDown, RoutingStrategies.Tunnel);
        ApplyThemeEffects();
    }

    protected override void OnClosed(EventArgs e)
    {
        ThemeService.Changed -= ApplyThemeEffects;
        base.OnClosed(e);
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        RecordPlacement();
        LayoutStore.Current.Flush();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        // 系統實際給的透明等級可能與要求不同 (例如 Windows 10 沒有 Mica、遠端桌面不支援模糊)
        if (change.Property == ActualTransparencyLevelProperty)
        {
            UpdateWindowBackground();
        }
        else if (change.Property == WindowStateProperty)
        {
            TrackPlacement();
        }
    }

    // ==================== 視窗位置記憶 ====================

    private List<ScreenArea> ScreenAreas() => Screens.All.Select(s => new ScreenArea(s.WorkingArea, s.Scaling)).ToList();

    /// <summary>還原上次的位置與大小；原本的螢幕不在時會移到看得到的地方，沒有紀錄時維持系統預設</summary>
    private void RestorePlacement()
    {
        if (WindowPlacement.Fit(LayoutStore.Current.Window, ScreenAreas(), new Size(MinWidth, MinHeight)) is not { } placement)
        {
            return;
        }

        WindowStartupLocation = WindowStartupLocation.Manual;
        Position = new PixelPoint(placement.X, placement.Y);
        Width = placement.Width;
        Height = placement.Height;
        if (placement.IsMaximized)
        {
            WindowState = WindowState.Maximized;
        }
    }

    /// <summary>
    /// 移動、縮放或最大化後記錄位置。延後到事件處理完才讀取：
    /// 最大化時系統會先送出新的位置，當下 WindowState 還是 Normal，直接記錄會把最大化的位置當成一般位置
    /// </summary>
    private void TrackPlacement()
    {
        if (_isTrackingPlacement || !IsVisible)
        {
            return;
        }

        _isTrackingPlacement = true;
        Dispatcher.UIThread.Post(() =>
        {
            _isTrackingPlacement = false;
            if (IsVisible)
            {
                RecordPlacement();
            }
        }, DispatcherPriority.Background);
    }

    private void RecordPlacement()
    {
        var store = LayoutStore.Current;
        if (WindowState == WindowState.Normal)
        {
            store.Window = new WindowPlacement(Position.X, Position.Y, ClientSize.Width, ClientSize.Height, false);
        }
        else if (WindowState == WindowState.Maximized && store.Window is { } normal)
        {
            store.Window = normal with { IsMaximized = true };
            // 最大化後被移到另一個螢幕：一般狀態的位置也移過去，下次才會在同一個螢幕最大化
            if (Screens.ScreenFromWindow(this) is { } screen && !screen.WorkingArea.Intersects(new PixelRect(normal.X, normal.Y,
                    (int)(normal.Width * screen.Scaling), (int)(normal.Height * screen.Scaling))))
            {
                store.Window = store.Window with { X = screen.WorkingArea.X, Y = screen.WorkingArea.Y };
            }
        }
    }

    // ==================== 版面選單 ====================

    /// <summary>目前頁面的面板容器；首頁、設定等沒有面板的頁面為 null</summary>
    internal DockHost? CurrentDockHost => PageHost.GetVisualDescendants().OfType<DockHost>()
        .FirstOrDefault(host => host.IsEffectivelyVisible && host.DataContext == (DataContext as MainWindowViewModel)?.CurrentView);

    private void OnLayoutButtonClick(object? sender, RoutedEventArgs e) =>
        new MenuFlyout { ItemsSource = BuildLayoutMenu(), Placement = PlacementMode.Top }.ShowAt(LayoutButton);

    internal List<Control> BuildLayoutMenu()
    {
        var items = new List<Control>();
        if (DataContext is not MainWindowViewModel vm)
        {
            return items;
        }

        if (CurrentDockHost is { } host)
        {
            items.AddRange(host.BuildLayoutMenu());
            items.Add(new Separator());
        }

        items.Add(DockHost.Item(vm.IsSidebarRight ? "SidebarToLeft" : "SidebarToRight", () => vm.MoveSidebar(!vm.IsSidebarRight)));
        items.Add(DockHost.Item(vm.IsSidebarCollapsed ? "SidebarExpand" : "SidebarCollapse", vm.ToggleSidebar));
        items.Add(new Separator());
        items.Add(DockHost.Item("LayoutResetAll", () =>
        {
            vm.ResetSidebar();
            LayoutStore.Current.ResetPages();
        }));
        return items;
    }

    // ==================== 側欄：拖拉換邊、調整寬度 ====================

    private void OnSidebarHandlePressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _sidebarDragStart = e.GetPosition(this);
            e.Pointer.Capture(SidebarHandle);
        }
    }

    private void OnSidebarHandleMoved(object? sender, PointerEventArgs e)
    {
        if (_sidebarDragStart is not { } start)
        {
            return;
        }

        var position = e.GetPosition(this);
        if (!_isDraggingSidebar && Math.Abs(position.X - start.X) < 6 && Math.Abs(position.Y - start.Y) < 6)
        {
            return;
        }

        _isDraggingSidebar = true;
        SidebarPreview.IsVisible = true;
        SidebarPreview.Width = SidebarHost.Bounds.Width;
        SidebarPreview.HorizontalAlignment = position.X > Bounds.Width / 2 ? HorizontalAlignment.Right : HorizontalAlignment.Left;
    }

    private void OnSidebarHandleReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_isDraggingSidebar && DataContext is MainWindowViewModel vm)
        {
            vm.MoveSidebar(e.GetPosition(this).X > Bounds.Width / 2);
        }

        EndSidebarDrag();
        e.Pointer.Capture(null);
    }

    private void OnSidebarHandleCaptureLost(object? sender, PointerCaptureLostEventArgs e) => EndSidebarDrag();

    private void EndSidebarDrag()
    {
        _sidebarDragStart = null;
        _isDraggingSidebar = false;
        SidebarPreview.IsVisible = false;
    }

    private void OnSidebarGripPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || DataContext is not MainWindowViewModel vm)
        {
            return;
        }

        if (e.ClickCount == 2)
        {
            vm.ResizeSidebar(SidebarLayout.DefaultWidth);
            vm.SaveSidebar();
            return;
        }

        _isResizingSidebar = true;
        SidebarGrip.Classes.Add("dragging");
        // 寬度動畫會讓側欄追不上滑鼠
        SidebarHost.Transitions = null;
        e.Pointer.Capture(SidebarGrip);
    }

    private void OnSidebarGripMoved(object? sender, PointerEventArgs e)
    {
        if (_isResizingSidebar && DataContext is MainWindowViewModel vm)
        {
            var x = e.GetPosition(RootGrid).X;
            vm.ResizeSidebar((vm.IsSidebarRight ? RootGrid.Bounds.Width - x : x) - SidebarMargin * 1.5);
        }
    }

    private void OnSidebarGripReleased(object? sender, PointerReleasedEventArgs e) => e.Pointer.Capture(null);

    private void OnSidebarGripCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (_isResizingSidebar)
        {
            _isResizingSidebar = false;
            SidebarGrip.Classes.Remove("dragging");
            ApplySidebarTransition();
            (DataContext as MainWindowViewModel)?.SaveSidebar();
        }
    }

    /// <summary>套用毛玻璃與動畫設定</summary>
    private void ApplyThemeEffects()
    {
        var useGlass = ThemeService.Current.IsGlass && ThemeService.TransparencyEnabled;
        TransparencyLevelHint = useGlass ? GlassLevels : OpaqueLevels;
        UpdateWindowBackground();

        Classes.Set("reduce-motion", ThemeService.ReduceMotion);
        ApplySidebarTransition();
    }

    private void ApplySidebarTransition()
    {
        SidebarHost.Transitions = ThemeService.ReduceMotion
            ? null
            : new Transitions
            {
                new DoubleTransition { Property = WidthProperty, Duration = TimeSpan.FromMilliseconds(150) }
            };
    }

    /// <summary>系統模糊生效時視窗必須透明才看得到；不支援時退回不透明底色</summary>
    private void UpdateWindowBackground()
    {
        var glassActive = ThemeService.Current.IsGlass
                          && ThemeService.TransparencyEnabled
                          && ActualTransparencyLevel != WindowTransparencyLevel.None;

        if (glassActive)
        {
            Background = Avalonia.Media.Brushes.Transparent;
        }
        else
        {
            // 清除本地值，回到 App.axaml 樣式的不透明底色
            ClearValue(BackgroundProperty);
        }
    }

    /// <summary>Ctrl+H 回首頁、Ctrl+, 開啟設定；考試中兩者都會忽略 (清單見 SettingsViewModel.KeyBindings)</summary>
    private void OnShortcutKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.Control || DataContext is not MainWindowViewModel vm)
        {
            return;
        }

        if (e.Key == Key.H)
        {
            e.Handled = true;
            vm.NavigateToPage("home");
        }
        else if (e.Key == Key.OemComma)
        {
            e.Handled = true;
            vm.OpenSettings();
        }
    }

    private void OnSidebarPointerEntered(object? sender, PointerEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
        {
            vm.SetSidebarHover(true);
        }
    }

    private void OnSidebarPointerExited(object? sender, PointerEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
        {
            vm.SetSidebarHover(false);
        }
    }

    private void OnSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
        {
            vm.UpdateResponsiveState(Bounds.Width);
        }

        TrackPlacement();
    }
}
