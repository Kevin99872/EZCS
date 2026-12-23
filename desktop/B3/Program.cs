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

        // 同步初始化資料庫，若失敗則直接終止應用（避免後續功能完全無法使用）
        try
        {
            LoggerService.Log("應用啟動...");
            ExamDbContext.Initialize();
            ExamCatalogDbContext.Initialize();
            // 資料庫預設留空：不再自動匯入題庫，使用者到「題庫」或「匯入」頁自行匯入
            LoggerService.Log("資料庫初始化完成");
        }
        catch (Exception ex)
        {
            LoggerService.LogError("數據庫初始化失敗", ex);
            // 資料庫無法初始化時不繼續啟動，避免後續所有功能崩潰
            Console.Error.WriteLine($"[FATAL] 資料庫初始化失敗，應用終止。\n{ex.Message}");
            Environment.Exit(1);
        }

        try
        {
            BuildAvaloniaApp()
                .StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex)
        {
            LoggerService.LogError("應用啟動失敗", ex);
            throw;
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