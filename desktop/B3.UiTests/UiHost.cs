using System.Collections.Concurrent;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Logging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using B3.Data;
using B3.Localization;
using B3.Models;
using B3.Services;
using B3.ViewModels;
using B3.Views;
using Microsoft.EntityFrameworkCore;

namespace B3.UiTests;

/// <summary>headless 平台的進入點：使用正式的 App，並以 Skia 實際繪圖 (可輸出 PNG)</summary>
public static class UiTestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
        .WithInterFont()
        .AfterSetup(_ => Logger.Sink = UiLogSink.Instance);
}

/// <summary>收集 Avalonia 的警告與錯誤 (繫結錯誤、版面錯誤、找不到資源…)</summary>
public sealed class UiLogSink : ILogSink
{
    public static UiLogSink Instance { get; } = new();

    private readonly ConcurrentQueue<string> _entries = new();

    public bool IsEnabled(LogEventLevel level, string area) => level >= LogEventLevel.Warning;

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate) =>
        Log(level, area, source, messageTemplate, Array.Empty<object?>());

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues)
    {
        if (IsEnabled(level, area) && !IsHiddenPanelNull(area, propertyValues))
        {
            _entries.Enqueue($"[{level}] [{area}] {messageTemplate} | {string.Join(" | ", propertyValues)} | {source}");
        }
    }

    /// <summary>「尚未選取」時本來就是 null 的屬性；綁定它們的面板此時是隱藏的，只忽略這幾個，其他一律視為錯誤</summary>
    private static readonly HashSet<string> OptionalSelections = new()
    {
        "SelectedProblem", "CurrentProblem", "SelectedCustomProvider", "SelectedHfModel", "PendingDelete", "PendingDeleteProblem",
        "CurrentReviewProblem", "SelectedSubmission", "SelectedExamProblem"
    };

    private static bool IsHiddenPanelNull(string area, object?[] values) =>
        area == LogArea.Binding && values.Length >= 4
        && values[3]?.ToString() == "Value is null." && OptionalSelections.Contains(values[2]?.ToString() ?? string.Empty);

    public void Clear() => _entries.Clear();

    public IReadOnlyList<string> Entries => _entries.ToArray();
}

/// <summary>介面測試共用工具：UI 執行緒排程、主視窗建立、資料重設、截圖</summary>
internal static class UiHost
{
    private static readonly Lazy<HeadlessUnitTestSession> Session = new(() =>
    {
        UiTestEnvironment.AssertIsolated();
        ExamDbContext.Initialize();
        ExamCatalogDbContext.Initialize();
        return HeadlessUnitTestSession.StartNew(typeof(UiTestAppBuilder), AvaloniaTestIsolationLevel.PerAssembly);
    });

    /// <summary>在 UI 執行緒執行測試內容；開始前重設資料庫、設定、語言與主題</summary>
    public static Task Run(Func<Task> test) => Session.Value.Dispatch(async () =>
    {
        ResetState();
        await test();
        return 0;
    }, CancellationToken.None);

    /// <summary>清空資料庫並把設定回到預設 (AI 指向無人聆聽的本機連接埠，不會連到真正的 Ollama)</summary>
    private static void ResetState()
    {
        using (var db = new ExamDbContext())
        {
            db.UserSubmissions.ExecuteDelete();
            db.ProblemReviews.ExecuteDelete();
            db.TestCases.ExecuteDelete();
            db.Problems.ExecuteDelete();
        }

        using (var catalog = new ExamCatalogDbContext())
        {
            catalog.ExamCategories.ExecuteDelete();
        }

        // 版面與視窗位置回到預設，前一個測試的調整不會影響下一個
        LayoutStore.Current.Flush();
        File.Delete(UiTestEnvironment.LayoutFile);
        LayoutStore.ReloadCurrent();

        ApplySettings(_ => { });
        UiLogSink.Instance.Clear();
    }

    /// <summary>以預設設定為基礎修改後存檔並套用</summary>
    public static AppSettings ApplySettings(Action<AppSettings> change)
    {
        var settings = new AppSettings { OllamaEndpoint = "http://127.0.0.1:9", ReduceMotion = true };
        change(settings);
        new LocalSettingsService().Save(settings);
        ((App)Application.Current!).ApplySettings(settings);
        return settings;
    }

    /// <summary>等待條件成立 (期間持續處理 UI 工作)，逾時則測試失敗</summary>
    public static async Task WaitFor(Func<bool> condition, string what, int timeoutMs = 15000)
    {
        var until = Environment.TickCount64 + timeoutMs;
        while (!condition())
        {
            Assert.True(Environment.TickCount64 < until, "等待逾時: " + what);
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(15);
        }
    }

    /// <summary>讓版面、繫結與短動畫都跑完</summary>
    public static async Task Settle(int ms = 80)
    {
        for (var i = 0; i < 3; i++)
        {
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(ms / 3);
        }

        Dispatcher.UIThread.RunJobs();
    }

    public static (MainWindow Window, MainWindowViewModel Vm) OpenMainWindow(double width = 1280, double height = 800)
    {
        var vm = new MainWindowViewModel();
        var window = new MainWindow { DataContext = vm, Width = width, Height = height };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, vm);
    }

    public static void Close(MainWindow window, MainWindowViewModel vm)
    {
        window.Close();
        vm.Dispose();
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>匯入 repo 內的原創 Python 題庫 (50 題)</summary>
    public static async Task ImportPythonBankAsync()
    {
        var path = Path.Combine(UiTestEnvironment.RepoRoot(), "EZCS-Original-Python-problem-list", "EZCS-Original-Python-problems.csv");
        using var service = new ProblemImportService();
        var preview = await service.PreviewSpreadsheetsAsync(new[] { path });
        var forms = service.BuildProblemForms(preview.Rows.ToList());
        await service.ImportProblemFormsAsync(forms, null, CancellationToken.None, true);
    }

    /// <summary>建立一題可自動判題的題目 (輸入 → 預期輸出)</summary>
    public static Problem AddProblem(string code, string examType = "TEST", string input = "1", string expected = "1", int cases = 1, string status = "Active")
    {
        using var db = new ExamDbContext();
        var problem = new Problem
        {
            ProblemCode = code, ExamType = examType, Title = "Title " + code, Description = "Description " + code,
            Difficulty = 1, Status = status, SolutionLanguage = "Python", SolutionCode = "print(input())",
            CreatedAt = DateTime.Now, UpdatedAt = DateTime.Now
        };
        for (var i = 1; i <= cases; i++)
        {
            problem.TestCases.Add(new TestCase { OrderIndex = i, Input = input, ExpectedOutput = expected, IsExample = i == 1 });
        }

        db.Problems.Add(problem);
        db.SaveChanges();
        return problem;
    }

    public static IEnumerable<T> Descendants<T>(this Visual root) where T : Visual => root.GetVisualDescendants().OfType<T>();

    /// <summary>截圖資料夾：設定環境變數 B3_UI_SHOTS 時才輸出，平常執行測試不留檔案</summary>
    public static string? ShotDir => Environment.GetEnvironmentVariable("B3_UI_SHOTS");

    public static void Shot(TopLevel window, string name)
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        using var frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        if (ShotDir is { Length: > 0 } dir)
        {
            Directory.CreateDirectory(dir);
            frame.Save(Path.Combine(dir, name + ".png"));
        }
    }
}
