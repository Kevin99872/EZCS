using System;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using B3.Services;
using B3.ViewModels;

namespace B3.Views;

/// <summary>
/// 主視窗 - 依主題切換視窗毛玻璃 (系統 Acrylic / Mica 模糊，由 Windows 合成，幾乎不佔程式效能)
/// 與側欄寬度動畫 (線性，減少動畫時關閉)
/// 連結: ThemeService.Changed / MainWindowViewModel.SidebarWidth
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

    public MainWindow()
    {
        InitializeComponent();
        SizeChanged += OnSizeChanged;
        ThemeService.Changed += ApplyThemeEffects;
        AddHandler(KeyDownEvent, OnShortcutKeyDown, RoutingStrategies.Tunnel);
        ApplyThemeEffects();
    }

    protected override void OnClosed(EventArgs e)
    {
        ThemeService.Changed -= ApplyThemeEffects;
        base.OnClosed(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        // 系統實際給的透明等級可能與要求不同 (例如 Windows 10 沒有 Mica、遠端桌面不支援模糊)
        if (change.Property == ActualTransparencyLevelProperty)
        {
            UpdateWindowBackground();
        }
    }

    /// <summary>套用毛玻璃與動畫設定</summary>
    private void ApplyThemeEffects()
    {
        var useGlass = ThemeService.Current.IsGlass && ThemeService.TransparencyEnabled;
        TransparencyLevelHint = useGlass ? GlassLevels : OpaqueLevels;
        UpdateWindowBackground();

        var reduceMotion = ThemeService.ReduceMotion;
        Classes.Set("reduce-motion", reduceMotion);
        SidebarHost.Transitions = reduceMotion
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
    }
}
