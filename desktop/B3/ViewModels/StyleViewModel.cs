using Avalonia.Media;
using B3.Localization;
using B3.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace B3.ViewModels;

/// <summary>
/// 樣式設定ViewModel - 主題選擇、字體、毛玻璃與動畫效果
/// 任一設定變更即儲存並立即套用
/// 連結: ThemeService (主題清單 / 套用) / App.ApplySettings
/// </summary>
public partial class StyleViewModel : ViewModelBase, IDisposable
{
    private const string DefaultFontFamily = "Segoe UI Variable Text, Microsoft JhengHei UI, Noto Sans TC";

    private readonly LocalSettingsService _settingsService = new();

    /// <summary>載入中不儲存 (避免建構時把預設值寫回設定檔)</summary>
    private bool _loading;

    /// <summary>主題清單</summary>
    public ObservableCollection<ThemeOption> Themes { get; }

    /// <summary>選取主題</summary>
    [ObservableProperty]
    private ThemeOption? selectedTheme;

    /// <summary>字體大小</summary>
    [ObservableProperty]
    private int fontSize = 14;

    /// <summary>介面字體</summary>
    [ObservableProperty]
    private string fontFamily = DefaultFontFamily;

    /// <summary>顯示進度條</summary>
    [ObservableProperty]
    private bool showProgress = true;

    /// <summary>毛玻璃主題使用視窗透明效果</summary>
    [ObservableProperty]
    private bool enableTransparency = true;

    /// <summary>減少動畫</summary>
    [ObservableProperty]
    private bool reduceMotion;

    /// <summary>樣式無法寫入設定檔時的說明；成功儲存後清空</summary>
    [ObservableProperty]
    private string saveError = string.Empty;

    public StyleViewModel()
    {
        Themes = new ObservableCollection<ThemeOption>(ThemeService.All.Select(p => new ThemeOption(p)));

        _loading = true;
        try
        {
            var settings = _settingsService.Load();
            FontSize = settings.FontSize;
            FontFamily = string.IsNullOrWhiteSpace(settings.FontFamily) ? DefaultFontFamily : settings.FontFamily;
            ShowProgress = settings.ShowProgress;
            EnableTransparency = settings.EnableTransparency;
            ReduceMotion = settings.ReduceMotion;
            var key = ThemeService.NormalizeKey(settings.ThemeName);
            SelectedTheme = Themes.FirstOrDefault(t => t.Key == key) ?? Themes[0];
        }
        catch (Exception ex)
        {
            LoggerService.LogError("載入樣式設定失敗", ex);
            SelectedTheme = Themes[0];
        }
        finally
        {
            _loading = false;
        }

        LocalizationService.Instance.LanguageChanged += OnLanguageChanged;
    }

    /// <summary>取消語言切換事件訂閱 (LocalizationService 為單例，不取消會讓每次開啟本頁的 ViewModel 都無法被回收)</summary>
    public void Dispose()
    {
        LocalizationService.Instance.LanguageChanged -= OnLanguageChanged;
        GC.SuppressFinalize(this);
    }

    /// <summary>目前主題是否為毛玻璃 (控制「毛玻璃效果」說明的提示)</summary>
    public bool IsGlassThemeSelected => SelectedTheme?.IsGlass == true;

    partial void OnFontSizeChanged(int value) => SaveAndApply();

    partial void OnFontFamilyChanged(string value) => SaveAndApply();

    partial void OnShowProgressChanged(bool value) => SaveAndApply();

    partial void OnEnableTransparencyChanged(bool value) => SaveAndApply();

    partial void OnReduceMotionChanged(bool value) => SaveAndApply();

    partial void OnSelectedThemeChanged(ThemeOption? value)
    {
        // 清單重建時可能短暫寫回 null，忽略之
        if (value == null)
        {
            return;
        }

        OnPropertyChanged(nameof(IsGlassThemeSelected));
        SaveAndApply();
    }

    /// <summary>恢復預設樣式 (只重設本頁的項目，不動其他設定)</summary>
    [RelayCommand]
    private void RestoreDefaults()
    {
        _loading = true;
        FontFamily = DefaultFontFamily;
        FontSize = 14;
        ShowProgress = true;
        EnableTransparency = true;
        ReduceMotion = false;
        SelectedTheme = Themes.FirstOrDefault(t => t.Key == ThemeService.DefaultKey) ?? Themes[0];
        _loading = false;
        SaveAndApply();
    }

    private void SaveAndApply()
    {
        if (_loading)
        {
            return;
        }

        try
        {
            var settings = _settingsService.Load();
            settings.ThemeName = SelectedTheme?.Key ?? settings.ThemeName;
            settings.FontFamily = FontFamily;
            settings.FontSize = FontSize;
            settings.ShowProgress = ShowProgress;
            settings.EnableTransparency = EnableTransparency;
            settings.ReduceMotion = ReduceMotion;

            // 先套用再存檔：檔案寫不進去時，本次使用期間仍看得到變更
            if (Avalonia.Application.Current is B3.App app)
            {
                app.ApplySettings(settings);
            }

            _settingsService.Save(settings);
            SaveError = string.Empty;
        }
        catch (Exception ex)
        {
            LoggerService.LogError("儲存樣式設定失敗", ex);
            SaveError = string.Format(LocalizationService.T("SettingsSaveFailedFmt"), ex.Message);
        }
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        foreach (var theme in Themes)
        {
            theme.RefreshText();
        }
    }
}

/// <summary>
/// 主題選項 - 縮圖預覽使用該主題自己的顏色繪製
/// </summary>
public partial class ThemeOption : ObservableObject
{
    private readonly ThemePalette _palette;

    public ThemeOption(ThemePalette palette)
    {
        _palette = palette;
        name = palette.Name;
        description = palette.Description;

        // 毛玻璃縮圖無法真的模糊，以不透明的近似色呈現
        PageBrush = Solid(palette.PageBg, opaque: true);
        SidebarBrush = Solid(palette.SidebarBg);
        SurfaceBrush = Solid(palette.Surface);
        PrimaryBrush = Solid(palette.Primary);
        TextBrush = Solid(palette.Text);
        MutedBrush = Solid(palette.MutedText);
        BorderBrush = Solid(palette.CardBorder);
        GlowBrush = Solid(palette.GlowA);
    }

    public string Key => _palette.Key;

    public bool IsGlass => _palette.IsGlass;

    public bool IsSystem => _palette.Key == ThemeService.SystemKey;

    /// <summary>類別標籤：毛玻璃 / 跟隨系統 / 深色 / 淺色</summary>
    public string Category => LocalizationService.T(IsSystem ? "ThemeTagAuto" : IsGlass ? "ThemeTagGlass" : _palette.IsDark ? "ThemeTagDark" : "ThemeTagLight");

    [ObservableProperty]
    private string name;

    [ObservableProperty]
    private string description;

    public IBrush PageBrush { get; }
    public IBrush SidebarBrush { get; }
    public IBrush SurfaceBrush { get; }
    public IBrush PrimaryBrush { get; }
    public IBrush TextBrush { get; }
    public IBrush MutedBrush { get; }
    public IBrush BorderBrush { get; }
    public IBrush GlowBrush { get; }

    public void RefreshText()
    {
        Name = _palette.Name;
        Description = _palette.Description;
        OnPropertyChanged(nameof(Category));
    }

    private static IBrush Solid(string hex, bool opaque = false)
    {
        var color = Color.Parse(hex);
        return new SolidColorBrush(opaque ? Color.FromArgb(0xFF, color.R, color.G, color.B) : color);
    }
}
