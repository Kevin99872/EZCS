using Avalonia;
using Avalonia.Rendering;
using System;
using System.IO;
using System.Threading;
using B3.Data;
using B3.Services;

namespace B3;

sealed class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            LoggerService.LogError("未處理的例外", e.ExceptionObject as Exception);
        System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            LoggerService.LogError("未觀察到的背景工作例外", e.Exception);
            e.SetObserved();
        };

        LoggerService.Log("應用啟動...");
        // 資料庫與介面框架的初始化互不相依，同時進行以縮短啟動時間；App 在建立主視窗前會等它完成
        App.DatabaseReady = System.Threading.Tasks.Task.Run(InitializeDatabase);

        try
        {
            BuildAvaloniaApp()
                .StartWithClassicDesktopLifetime(args);

            // Avalonia 結束時會改寫結束代碼，必須在它之後設定
            if (App.StartupError != null)
            {
                Environment.ExitCode = 1;
            }
        }
        catch (Exception ex)
        {
            LoggerService.LogError("應用啟動失敗", ex);
            throw;
        }
    }

    /// <summary>初始化資料庫；失敗時不進入主畫面，改開啟錯誤視窗說明位置與原因</summary>
    private static void InitializeDatabase()
    {
        try
        {
            ExamDbContext.Initialize();
            ExamCatalogDbContext.Initialize();
            // 資料庫預設留空：不再自動匯入題庫，使用者到「題庫」或「匯入」頁自行匯入
            LoggerService.Log("資料庫初始化完成");
        }
        catch (Exception ex)
        {
            LoggerService.LogError("數據庫初始化失敗", ex);
            // 圖形介面的使用者看不到 stderr，只輸出文字會像是程式打不開
            Console.Error.WriteLine($"[FATAL] 資料庫初始化失敗，應用終止。\n{ex.Message}");
            App.StartupError = ex;
        }
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
#if WINDOWS
            // Prefer Skia GPU renderer on Windows for smoother GPU-accelerated rendering
            .UseSkia()
#endif
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
            // 渲染頻率交給平台 (與螢幕更新率同步)。
            // 不可再強制提高計時器頻率：實測強制 200fps 會讓程式閒置時就佔用約 60% 的 CPU 核心。
}