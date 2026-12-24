using System.Reflection;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Threading;
using AvaloniaEdit;
using B3;
using B3.Data;
using B3.Models;
using B3.Services;
using B3.ViewModels;
using B3.Views;

namespace EzcsRecorder;

public static class RecorderAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
        .WithInterFont();
}

/// <summary>
/// 用法: Recorder &lt;import|exam|ai|themes|hero|shots&gt; &lt;zh|en&gt; &lt;輸出資料夾&gt;
/// 環境變數 FFMPEG 指定 ffmpeg 執行檔 (shots 不需要)
/// </summary>
internal static class Program
{
    private const string BankUrl = "https://github.com/Kevin99872/EZCS/raw/main/EZCS-Original-Python-problem-list/EZCS-Original-Python-problems.csv";
    private const string BankFile = "EZCS-Original-Python-problem-list/EZCS-Original-Python-problems.csv";

    /// <summary>示範用的兩題：第一題寫正確解，第二題寫出常見的閏年漏洞</summary>
    private static readonly string[] DemoProblems = { "EZPY001", "EZPY005" };
    private const string GoodCode = "c = int(input())\nf = c * 9 / 5 + 32\nprint(f\"{f:.1f}\")";
    private const string BadCode = "y = int(input())\nprint(\"閏年\" if y % 4 == 0 else \"平年\")";

    private static string _clip = "", _lang = "", _out = "", _ffmpeg = "";

    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        (_clip, _lang, _out) = (args[0], args[1], Path.GetFullPath(args[2]));
        _ffmpeg = Environment.GetEnvironmentVariable("FFMPEG") ?? "ffmpeg";
        Directory.CreateDirectory(_out);

        // 必須早於任何 B3 程式碼：資料庫與設定檔都放在用完即丟的暫存資料夾
        var dataDir = Path.Combine(Path.GetTempPath(), "EzcsRecorder", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dataDir);
        Environment.SetEnvironmentVariable("B3_DATA_DIR", dataDir);
        try
        {
            AssertIsolated(dataDir);
            Log("資料夾已隔離");
            ExamDbContext.Initialize();
            ExamCatalogDbContext.Initialize();
            var session = HeadlessUnitTestSession.StartNew(typeof(RecorderAppBuilder), AvaloniaTestIsolationLevel.PerAssembly);
            session.Dispatch(async () =>
            {
                await RunAsync();
                return 0;
            }, CancellationToken.None).GetAwaiter().GetResult();
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { Directory.Delete(dataDir, true); } catch { /* 暫存資料夾刪不掉不影響結果 */ }
        }
    }

    private static readonly System.Diagnostics.Stopwatch Clock = System.Diagnostics.Stopwatch.StartNew();

    public static void Log(string text) => Console.WriteLine($"[{Clock.Elapsed.TotalSeconds,6:0.0}s] {text}");

    /// <summary>沒有隔離就直接中止，絕不碰到使用者真正的題庫、作答紀錄與設定 (內含 API Key)</summary>
    private static void AssertIsolated(string dataDir)
    {
        if (!AppPaths.DataDirectory.StartsWith(dataDir, StringComparison.OrdinalIgnoreCase)
            || !Path.GetFullPath(new LocalSettingsService().SettingsPath).StartsWith(dataDir, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("資料夾未隔離，中止錄影: " + AppPaths.DataDirectory);
        }
    }

    private static string Raw => Path.Combine(_out, $"{_clip}.{_lang}.raw.mkv");
    private static string Out(string extension) => Path.Combine(_out, $"{_clip}.{_lang}.{extension}");

    private static async Task RunAsync()
    {
        var settings = new AppSettings
        {
            UiLanguage = _lang == "zh" ? "zh-TW" : "en-US", ThemeName = "light",
            OllamaModel = "qwen2.5:7b", QuestionsPerExam = 2, ShuffleQuestions = false
        };
        new LocalSettingsService().Save(settings);
        ((App)Application.Current!).ApplySettings(settings);
        if (_clip != "import")
        {
            await ImportBankAsync();
        }

        Log("建立視窗");
        var stage = new Stage(_lang);
        await stage.Hold(1);
        Log("畫面就緒");
        if (_clip == "shots")
        {
            await Shots(stage);
            return;
        }

        Func<Stage, Task> scene = _clip switch
        {
            "import" => Import,
            "exam" => Exam,
            "ai" => Ai,
            "themes" => Themes,
            "hero" => Hero,
            _ => throw new ArgumentException("未知的片段: " + _clip)
        };
        await scene(stage);
        await stage.StopRecording();
        if (_clip != "hero")
        {
            stage.WriteCaptions(Out("vtt"));
        }

        stage.WriteMeta(Out("json"));
    }

    private static async Task ImportBankAsync()
    {
        var dir = new DirectoryInfo(Environment.CurrentDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, BankFile)))
        {
            dir = dir.Parent;
        }

        var path = Path.Combine(dir?.FullName ?? throw new DirectoryNotFoundException("請在專案資料夾內執行"), BankFile);
        using var service = new ProblemImportService();
        var preview = await service.PreviewSpreadsheetsAsync(new[] { path });
        await service.ImportProblemFormsAsync(service.BuildProblemForms(preview.Rows.ToList()), null, CancellationToken.None, true);
    }

    // ==================== 片段 ====================

    private static async Task Import(Stage s)
    {
        s.StartRecording(_ffmpeg, Raw);
        s.Chapter("空的首頁", "Empty home");
        s.Say("第一次啟動時沒有題庫，先到「匯入」頁。", "A fresh install has no question banks yet, so start on the Import page.");
        await s.Hold(2.4);
        await s.Click(s.Nav("import"));
        await s.Hold(1.2);

        s.Chapter("貼上題庫網址", "Paste the bank URL");
        s.Say("切換到「表單匯入」，貼上題庫的 CSV 連結。", "Switch to Spreadsheet Import and paste the CSV link of a bank.");
        await s.Click(s.All<TabItem>().Last());
        await s.Hold(1);
        var box = s.All<TextBox>().First(t => t.PlaceholderText == B3.Localization.LocalizationService.T("ImportUrlHint"));
        await s.Click(box, 0.3);
        await s.Hold(0.4);
        await s.Window.Clipboard!.SetTextAsync(BankUrl);
        s.Key(Key.V, RawInputModifiers.Control);
        await s.Hold(1.2);
        if (box.Text != BankUrl)
        {
            throw new InvalidOperationException("網址沒有貼上: " + box.Text);
        }

        s.Chapter("載入並檢查", "Load and check");
        s.Say("按「從網址載入」，程式會下載檔案並逐列檢查格式。", "Click Load from URL. EZCS downloads the file and checks every row.");
        var vm = (ImportViewModel)s.Vm.CurrentView;
        await s.Click(s.Btn("ImportFromUrl"));
        await s.Until(() => vm.PreviewRows.Count > 0 && vm.IsNotBusy, "題庫下載");
        await s.Hold(0.8);
        s.Poster(Out("png"));
        await s.Hold(0.6);
        await s.MoveTo(new Point(760, 520));
        await s.Wheel(-1, 14);
        s.Say("每一列是一筆測資，下方可以預覽解析的結果。", "Each row is one test case. The preview below shows how it was read.");
        await s.Hold(3);
        await s.Wheel(1, 16);
        await s.Hold(0.5);

        s.Chapter("匯入", "Import");
        s.Say("確認無誤後按「匯入 / 更新」。", "Everything looks right, so click Import / Update.");
        await s.Click(s.Btn("ImportUpdate"));
        var loaded = vm.ImportStatusMessage;
        await s.Until(() => vm.IsNotBusy && vm.ImportStatusMessage != loaded, "匯入");
        await s.MoveTo(new Point(640, 400));
        s.Say("題目寫進本機資料庫，之後不需要網路。", "The questions are saved on your computer. No network needed from here on.");
        await s.Wheel(1, 6);
        await s.Hold(2.6);

        s.Chapter("開始使用", "Ready to use");
        await s.Click(s.Nav("home"));
        s.Say("回到首頁，50 題的題庫已經可以練習。", "Back on Home, the 50-question bank is ready to practise.");
        await s.Hold(3.5);
    }

    private static async Task<ExamViewModel> OpenExamSetup(Stage s)
    {
        await s.Click(s.Btn("StartPractice"));
        await s.Until(() => s.Vm.CurrentView is ExamViewModel { AvailableQuestionCount: > 0 }, "考前設定");
        var exam = (ExamViewModel)s.Vm.CurrentView;
        exam.EditableQuestionCount = DemoProblems.Length;
        await PinQuestions(exam);
        return exam;
    }

    /// <summary>
    /// 抽題維持程式原本的隨機流程，只替它挑一個會抽到示範題目的亂數種子，讓每次錄影的題目相同
    /// </summary>
    private static async Task PinQuestions(ExamViewModel exam)
    {
        var load = typeof(ExamViewModel).GetMethod("GetExamProblemsAsync", BindingFlags.Static | BindingFlags.NonPublic)!;
        var problems = await (Task<List<Problem>>)load.Invoke(null, new object[] { exam.EditableExamType })!;
        for (var seed = 0; seed < 200000; seed++)
        {
            var picked = ExamViewModel.PickProblems(problems, DemoProblems.Length, "全部", false, new Random(seed));
            if (picked.Select(p => p.ProblemCode).SequenceEqual(DemoProblems))
            {
                typeof(ExamViewModel).GetField("_random", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(exam, new Random(seed));
                return;
            }
        }

        throw new InvalidOperationException("找不到合適的亂數種子");
    }

    private static async Task WriteCode(Stage s, string code, double speed)
    {
        await s.Click(s.All<TextEditor>().First(), 0.55, 0.3);
        await s.Hold(0.2);
        s.Key(Key.A, RawInputModifiers.Control);
        await s.Hold(0.25);
        var lines = code.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            await s.Type((i > 0 ? "\n" : "") + lines[i], speed);
            await s.Hold(0.15);
        }
    }

    private static async Task Submit(Stage s, ExamViewModel exam)
    {
        var answered = exam.AnsweredCount;
        await s.Click(s.Btn("SubmitAnswer"));
        await s.Until(() => exam.AnsweredCount > answered && !exam.IsJudging, "判題");
    }

    private static async Task Exam(Stage s)
    {
        s.StartRecording(_ffmpeg, Raw);
        s.Chapter("選題庫", "Pick a bank");
        s.Say("在首頁選好題庫，按「開始練習」。", "Pick a bank on Home and click Start Practice.");
        await s.Hold(1.4);
        var exam = await OpenExamSetup(s);
        s.Chapter("考前設定", "Exam setup");
        s.Say("設定題數、時間與程式語言，再按「確認開始」。", "Set the question count, time limit and language, then click Start.");
        await s.Hold(2.8);
        await s.Click(s.Btn("ConfirmStart"));
        s.Say("倒數三秒後開始計時。", "A three-second countdown, then the clock starts.");
        await s.Until(() => exam is { IsExamActive: true, IsPreparingExam: false } && s.All<TextEditor>().Any(), "考試開始");
        CheckProblem(exam, 0);

        s.Chapter("寫程式並試跑", "Write and run");
        s.Say("左邊是題目與範例測資，右邊直接寫程式。", "The question and sample cases are on the left. Write your code on the right.");
        await s.Hold(1.2);
        await WriteCode(s, GoodCode, 17);
        s.Say("按「試跑程式」，先用範例測資看結果。", "Click Run Code to try it against the sample case first.");
        await s.Click(s.Btn("RunCode"));
        await s.Until(() => !exam.IsJudging && exam.OutputResult.Contains("Actual"), "試跑");
        await s.Hold(1.4);
        s.Poster(Out("png"));
        await s.Hold(1);

        s.Chapter("提交判題", "Submit");
        s.Say("提交後會跑完全部測資，這題全數通過，自動換下一題。", "Submitting runs every test case. All of them pass, and the next question opens.");
        await Submit(s, exam);
        Check(exam.IsJudgeOk, "第一題應為正確");
        CheckProblem(exam, 1);
        await s.Hold(3);

        s.Chapter("答錯會怎樣", "When it is wrong");
        s.Say("第二題故意少寫整百年份的規則。", "For the second question, we leave out the century rule on purpose.");
        await WriteCode(s, BadCode, 18);
        await s.Hold(0.4);
        s.Say("判題結果會列出沒通過的那筆測資，然後進入結算。", "The judge records which case failed, then the result page opens.");
        await Submit(s, exam);
        await s.Until(() => s.Vm.CurrentView is ExamResultViewModel, "結算頁");
        s.Chapter("結算", "Results");
        await s.Hold(1.2);
        s.Say("結算頁有成績、你的程式碼，以及預期與實際輸出的對照。", "Results show your score, your code, and expected output next to actual output.");
        await s.Click(s.All<ListBoxItem>().First(i => i.DataContext is Problem { ProblemCode: "EZPY005" }));
        await s.Hold(0.6);
        await s.MoveTo(new Point(790, 330));
        await s.Hold(3.6);
    }

    private static void CheckProblem(ExamViewModel exam, int index) =>
        Check(exam.CurrentProblem?.ProblemCode == DemoProblems[index], "題目與腳本不符: " + exam.CurrentProblem?.ProblemCode);

    private static void Check(bool ok, string message)
    {
        if (!ok)
        {
            throw new InvalidOperationException(message);
        }
    }

    /// <summary>不錄影，直接走到結算頁 (第一題正確、第二題錯誤)</summary>
    private static async Task<ExamResultViewModel> GoToResult(Stage s, Func<ExamViewModel, Task>? beforeSubmit = null)
    {
        var exam = await OpenExamSetup(s);
        await s.Click(s.Btn("ConfirmStart"));
        await s.Until(() => exam is { IsExamActive: true, IsPreparingExam: false } && s.All<TextEditor>().Any(), "考試開始");
        CheckProblem(exam, 0);
        await WriteCode(s, GoodCode, 60);
        if (beforeSubmit != null)
        {
            await beforeSubmit(exam);
        }

        await Submit(s, exam);
        Check(exam.IsJudgeOk, "第一題應為正確");
        await WriteCode(s, BadCode, 60);
        await Submit(s, exam);
        await s.Until(() => s.Vm.CurrentView is ExamResultViewModel, "結算頁");
        await s.Hold(0.6);
        var result = (ExamResultViewModel)s.Vm.CurrentView;
        Check(result.CorrectCount == 1 && result.SelectedSubmission is { IsCorrect: false }, "結算頁應選取答錯的提交");
        return result;
    }

    private static async Task Ai(Stage s)
    {
        var result = await GoToResult(s);
        s.StartRecording(_ffmpeg, Raw);
        s.Chapter("答錯的提交", "A wrong submission");
        s.Say("結算頁選到答錯的那次提交，AI 助教就知道題目、程式碼與判題輸出。", "Select a wrong submission. The AI tutor already has the question, your code and the judge output.");
        await s.Hold(0.8);
        await s.Click(s.All<ListBoxItem>().First(i => i.DataContext is Problem { ProblemCode: "EZPY005" }));
        await s.Hold(2.2);

        s.Chapter("提問", "Ask");
        var prompt = Environment.GetEnvironmentVariable("EZCS_PROMPT") ?? "ChatQuick4";
        var label = B3.Localization.LocalizationService.T(prompt);
        s.Say($"點「{label}」，不用自己描述問題。", $"Click \"{label}\". No need to explain the problem yourself.");
        await s.Click(s.Btn(prompt));
        await s.Hold(1);
        s.Say("回答由這台電腦上的 Ollama 模型產生，不需要 API Key。", "The answer comes from an Ollama model on this computer. No API key needed.");
        // 先以真實速度錄；電腦較慢時才快轉，並在字幕註明
        await RealTimeThenFast(s, () => result.Chat.Messages[^1].Content.Length > 0 || !result.Chat.IsBusy, 4, 20);
        s.Chapter("閱讀回答", "Read the answer");
        await RealTimeThenFast(s, () => !result.Chat.IsBusy, 14, 10);
        Check(!result.Chat.Messages[^1].IsError, "AI 回答失敗: " + result.Chat.Messages[^1].Content);
        File.WriteAllText(Out("reply.txt"), result.Chat.Messages[^1].Content);

        s.Say("回答可以往上捲動閱讀，也能繼續追問。", "Scroll through the answer, or ask a follow-up.");
        var chat = s.All<AiChatView>().First();
        await s.MoveTo(s.Center(chat, 0.5, 0.5));
        await s.Wheel(1, 40);
        await s.Hold(3);
        s.Poster(Out("png"));
        await s.Wheel(-1, 7);
        await s.Hold(3);
        await s.Wheel(-1, 40);
        await s.Hold(3);
    }

    private static async Task RealTimeThenFast(Stage s, Func<bool> done, double realSeconds, int speed)
    {
        for (var end = s.Time + realSeconds; !done() && s.Time < end;)
        {
            await s.Frame();
        }

        if (!done())
        {
            s.Say("（以下快轉）", "(Sped up from here.)");
            await s.FastForward(speed, () => s.Until(done, "AI 回答", 900));
        }
    }

    private static async Task Themes(Stage s)
    {
        s.StartRecording(_ffmpeg, Raw);
        s.Chapter("樣式頁", "Style page");
        s.Say("到「樣式」頁換主題，點縮圖就會立刻套用。", "Open Style to change the theme. Click a preview and it applies at once.");
        await s.Hold(1);
        await s.Click(s.Nav("style"));
        await s.Hold(1.6);

        ListBoxItem Tile(string key) => s.All<ListBoxItem>().First(i => i.DataContext is ThemeOption t && t.Key == key);

        s.Chapter("切換主題", "Switch themes");
        await s.Click(Tile("dark"), 0.5, 0.35);
        s.Say("深色主題適合長時間練習。", "Dark is easy on the eyes for long sessions.");
        await s.Hold(2);
        await s.MoveTo(new Point(600, 420));
        foreach (var (key, zh, en) in new[]
                 {
                     ("forest", "也有森林、琥珀等不同色調。", "There are other palettes too, such as Forest and Amber."),
                     ("amber", "", ""),
                     ("sakura", "櫻花與薄荷是淺色主題。", "Sakura and Mint are light themes."),
                     ("mint", "", "")
                 })
        {
            await ScrollTo(s, Tile(key));
            if (zh.Length > 0)
            {
                s.Say(zh, en);
            }

            await s.Click(Tile(key), 0.5, 0.35);
            await s.Hold(1.6);
            if (key == "sakura")
            {
                s.Poster(Out("png"));
            }

            await s.Frame();
        }

        s.Chapter("字體大小", "Font size");
        s.Say("右側可以放大介面字體，最大到 20。", "Adjust the interface font size on the right, up to 20.");
        var size = s.All<NumericUpDown>().First();
        for (var i = 0; i < 3; i++)
        {
            await s.Click(s.Center(size, 1).WithX(s.Center(size, 1).X - 48));
            await s.Hold(0.45);
        }

        await s.Hold(1.2);
        for (var i = 0; i < 3; i++)
        {
            await s.Click(s.Center(size, 1).WithX(s.Center(size, 1).X - 16));
            await s.Hold(0.2);
        }

        await s.MoveTo(new Point(600, 420));
        await s.Wheel(1, 14);
        await s.Hold(0.4);
        s.Say("設定會自動儲存，下次開啟仍會套用。", "Your choice is saved automatically and applies next time.");
        await s.Click(Tile("light"), 0.5, 0.35);
        await s.Hold(2.4);
    }

    /// <summary>用滾輪把主題縮圖捲到畫面內</summary>
    private static async Task ScrollTo(Stage s, Control target)
    {
        for (var i = 0; i < 30; i++)
        {
            var y = s.Center(target).Y;
            if (y is > 260 and < 600)
            {
                return;
            }

            await s.Wheel(y >= 600 ? -1 : 1, 1);
        }
    }

    private static async Task Hero(Stage s)
    {
        var exam = await OpenExamSetup(s);
        await s.Click(s.Btn("ConfirmStart"));
        await s.Until(() => exam is { IsExamActive: true, IsPreparingExam: false } && s.All<TextEditor>().Any(), "考試開始");
        CheckProblem(exam, 0);
        await s.Click(s.All<TextEditor>().First(), 0.55, 0.3);
        await s.Hold(0.5);
        s.StartRecording(_ffmpeg, Raw);
        await s.Hold(0.8);
        await WriteCode(s, GoodCode, 15);
        await s.Hold(0.4);
        await s.Click(s.Btn("RunCode"));
        await s.Until(() => !exam.IsJudging && exam.OutputResult.Contains("Actual"), "試跑");
        await s.Hold(1);
        s.Poster(Out("png"));
        await s.Hold(0.6);
        await Submit(s, exam);
        Check(exam.IsJudgeOk, "應為正確");
        await s.MoveTo(new Point(1010, 440));
        await s.Hold(2.6);
    }

    // ==================== 截圖 ====================

    private static async Task Shots(Stage s)
    {
        async Task Shot(string name)
        {
            s.Window.MouseMove(new Point(1275, 715));
            await s.Hold(0.8);
            s.SavePng(Path.Combine(_out, "shots", $"{name}.{_lang}.png"));
        }

        await GoToResult(s, async exam =>
        {
            await s.Click(s.Btn("RunCode"));
            await s.Until(() => !exam.IsJudging && exam.OutputResult.Contains("Actual"), "試跑");
            await Shot("exam");
        });
        await s.Click(s.All<ListBoxItem>().First(i => i.DataContext is Problem { ProblemCode: "EZPY005" }));
        await Shot("result");

        await s.Click(s.Nav("home"));
        await s.Hold(1);
        await Shot("home");

        await s.Click(s.Nav("question"));
        var list = (ProblemListViewModel)s.Vm.CurrentView;
        await s.Until(() => !list.IsLoading && list.Problems.Count > 0, "題目清單");
        await s.Click(s.All<ListBoxItem>().First(i => i.DataContext is Problem));
        await s.Hold(0.6);
        await WriteCode(s, GoodCode, 60);
        await s.Click(s.All<ListBoxItem>().First(i => i.DataContext is EditorFileItem { Name: "input.txt" }));
        await s.Hold(0.4);
        await WriteCode(s, "100", 60);
        await s.Click(s.All<ListBoxItem>().First(i => i.DataContext is EditorFileItem { Name: "main.py" }));
        await s.Hold(0.4);
        await s.Click(s.Btn("RunCode"));
        await s.Until(() => !list.IsRunning && list.CompilerOutput.Contains("212"), "試跑");
        await Shot("question");

        await s.Click(s.Nav("bank"));
        var bank = (BankViewModel)s.Vm.CurrentView;
        await s.Until(() => bank.Banks.Count > 0, "題庫");
        bank.Banks[0].IsExpanded = true;
        await Shot("bank");

        await s.Click(s.Nav("import"));
        await s.Hold(0.6);
        await s.Click(s.All<TabItem>().Last());
        await s.Hold(0.4);
        ((ImportViewModel)s.Vm.CurrentView).ImportUrl = BankUrl;
        await Shot("import");

        await s.Click(s.Nav("style"));
        await Shot("themes");

        await s.Click(s.Nav("localai"));
        var llm = (LocalLlmViewModel)s.Vm.CurrentView;
        await s.Until(() => !llm.IsChecking && !llm.IsSearching, "偵測 Ollama");
        await Shot("localai");
    }
}
