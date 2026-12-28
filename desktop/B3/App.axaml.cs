using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core;
using Avalonia.Data.Core.Plugins;
using System;
using System.Linq;
using Avalonia.Markup.Xaml;
using B3.ViewModels;
using B3.Views;
using B3.Services;
using Avalonia.Styling;

namespace B3;

public partial class App : Application
{
    public Models.AppSettings CurrentSettings { get; private set; } = new Models.AppSettings();

    /// <summary>啟動前就發生的致命錯誤 (資料庫無法開啟)；不為 null 時只顯示錯誤視窗，不進入主畫面</summary>
    public static Exception? StartupError { get; set; }

    /// <summary>背景進行的資料庫初始化；建立主視窗前必須等它完成，StartupError 才有正確的值。連結: Program.Main</summary>
    public static System.Threading.Tasks.Task? DatabaseReady { get; set; }

    private readonly Services.LocalSettingsService _settingsService = new Services.LocalSettingsService();
    private MainWindowViewModel? _mainWindowViewModel;

    public override void Initialize()
    {
        LoggerService.LogDebug("App.Initialize() 開始...");
        try
        {
            AvaloniaXamlLoader.Load(this);
            LoggerService.LogDebug("Xaml資源加載完成");
            // 載入本機設定並套用樣式
            try
            {
                CurrentSettings = _settingsService.Load();
                ApplySettings(CurrentSettings);
                LoggerService.LogDebug("本機樣式設定已載入並套用");
            }
            catch (Exception ex)
            {
                LoggerService.LogError("載入或套用本機樣式設定時發生錯誤", ex);
            }
        }
        catch (Exception ex)
        {
            LoggerService.LogError("Xaml加載失敗", ex);
            throw;
        }
    }

    public override void OnFrameworkInitializationCompleted()
    {
        LoggerService.LogDebug("App.OnFrameworkInitializationCompleted() 開始...");
        try
        {
            DatabaseReady?.Wait();
            if (StartupError != null && ApplicationLifetime is IClassicDesktopStyleApplicationLifetime failed)
            {
                failed.MainWindow = new StartupErrorWindow(AppPaths.DataDirectory, StartupError);
            }
            else if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                _mainWindowViewModel = new MainWindowViewModel();
                var mainWindow = new MainWindow
                {
                    DataContext = _mainWindowViewModel,
                };
                desktop.MainWindow = mainWindow;
                // 應用程式結束時釋放 MainWindowViewModel 資源
                desktop.ShutdownRequested += (_, __) => _mainWindowViewModel?.Dispose();
                LoggerService.LogDebug("主窗口創建成功");
            }

            base.OnFrameworkInitializationCompleted();
            LoggerService.Log("App 初始化完成");
        }
        catch (Exception ex)
        {
            LoggerService.LogError("App 初始化失敗", ex);
            throw;
        }
    }

    /// <summary>
    /// 將 AppSettings 套用到全域資源
    /// </summary>
    public void ApplySettings(Models.AppSettings settings)
    {
        if (settings == null) return;
        CurrentSettings = settings;

        // 套用介面語言
        Localization.LocalizationService.Instance.SetLanguage(settings.UiLanguage);

        // 更新資源字典
        try
        {
            Resources["GlobalFontSize"] = (double)settings.FontSize;
            Resources["GlobalFontFamily"] = new Avalonia.Media.FontFamily(settings.FontFamily ?? string.Empty);
            Resources["ShowProgress"] = settings.ShowProgress;

            // 主題、毛玻璃與動畫設定 (調色盤定義於 ThemeService.All)
            ThemeService.Apply(this, settings);
        }
        catch (Exception ex)
        {
            LoggerService.LogError("ApplySettings 失敗", ex);
        }
    }
}