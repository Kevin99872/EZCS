using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using B3.Models;
using B3.Data;
using B3.Services;
using B3.Localization;
using Avalonia.Threading;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace B3.ViewModels;

/// <summary>
/// 考試ViewModel - 管理考試流程 計時器 題目隨機抽選 答案判題
/// 職責: 控制考試狀態 呼叫TestCaseRepository進行自動判題
/// 綁定: ExamView
/// </summary>
public partial class ExamViewModel : ViewModelBase, IDisposable
{
    private readonly ProblemRepository _problemRepo;
    private readonly TestCaseRepository _testCaseRepo;
    private readonly UserSubmissionRepository _submissionRepo;
    private readonly CodeJudgeService _judgeService = new();
    private readonly OllamaService _ollamaService = new();
    private readonly LocalSettingsService _settingsService = new();
    private ExamDbContext? _dbContext;
    private DispatcherTimer? _examTimer;
    private List<Problem> _remainingProblems = new();
    private bool _isDisposed;

    /// <summary>離開考試頁時中止進行中的 AI 呼叫</summary>
    private readonly CancellationTokenSource _aiCts = new();
    
    /// <summary>本次考試的題目清單（用於結算畫面顯示）</summary>
    [ObservableProperty]
    private ObservableCollection<Problem> examProblems = new();

    /// <summary>本次考試的提交記錄（用於結算畫面顯示）</summary>
    [ObservableProperty]
    private ObservableCollection<UserSubmission> examSubmissions = new();

    [ObservableProperty]
    private Problem? selectedExamProblem;

    [ObservableProperty]
    private UserSubmission? selectedSubmission;
    private readonly Random _random = new();

    /// <summary>取消考試設定時的回呼</summary>
    public Action? RequestHomeNavigation { get; set; }

    /// <summary>考試結束時的回呼 - 切換到結算畫面</summary>
    public Action<ExamResultViewModel>? RequestResultNavigation { get; set; }

    /// <summary>當前考題</summary>
    [ObservableProperty]
    private Problem? currentProblem;

    /// <summary>當前考題的測試案例</summary>
    [ObservableProperty]
    private ObservableCollection<TestCase> currentTestCases = new();

    /// <summary>Code Space 工作區 (檔案清單 / 檔案管理 / 編輯內容) - 連結: CodeWorkspaceView</summary>
    public EditorWorkspace Workspace { get; } = new();

    /// <summary>使用者提交的程式碼 (主要程式檔內容)</summary>
    public string UserCode
    {
        get => Workspace.SourceCode;
        set => Workspace.SourceCode = value;
    }

    /// <summary>執行輸出結果</summary>
    [ObservableProperty]
    private string outputResult = string.Empty;

    /// <summary>剩餘考試時間(秒)</summary>
    [ObservableProperty]
    private int remainingSeconds = 0;

    /// <summary>格式化剩餘時間</summary>
    [ObservableProperty]
    private string remainingTimeText = "00:00";

    /// <summary>考試是否進行中</summary>
    [ObservableProperty]
    private bool isExamActive = false;

    /// <summary>考試尚未開始</summary>
    [ObservableProperty]
    private bool isExamInactive = true;

    /// <summary>是否顯示考前卡片</summary>
    [ObservableProperty]
    private bool isPreExamVisible = true;

    /// <summary>是否顯示考前準備倒數</summary>
    [ObservableProperty]
    private bool isPreparingExam = false;

    /// <summary>考前倒數秒數</summary>
    [ObservableProperty]
    private int preparationSeconds = 3;

    /// <summary>當前可用題庫數量</summary>
    [ObservableProperty]
    private int availableQuestionCount = 0;

    /// <summary>可設定的作答題數</summary>
    [ObservableProperty]
    private int editableQuestionCount = 20;

    /// <summary>考試計時預覽文字</summary>
    [ObservableProperty]
    private string examTimerPreviewText = "60:00";

    /// <summary>當前題目编號</summary>
    [ObservableProperty]
    private int currentProblemNumber = 0;

    /// <summary>格式化題目統計文字</summary>
    [ObservableProperty]
    private string problemCountText = "0/0";

    /// <summary>目前已答題數</summary>
    [ObservableProperty]
    private int answeredCount = 0;

    /// <summary>總題數</summary>
    [ObservableProperty]
    private int totalProblems = 0;

    /// <summary>是否判題中</summary>
    [ObservableProperty]
    private bool isJudging = false;

    /// <summary>是否可提交</summary>
    [ObservableProperty]
    private bool isNotJudging = true;

    /// <summary>考試類型</summary>
    [ObservableProperty]
    private string examType = "TQC";

    /// <summary>考試時間(分鐘)</summary>
    [ObservableProperty]
    private int examDurationMinutes = 60;

    /// <summary>可選考照類型</summary>
    [ObservableProperty]
    private ObservableCollection<string> examTypes = new();

    /// <summary>可選語言</summary>
    [ObservableProperty]
    private ObservableCollection<string> languages = new();

    /// <summary>選取語言</summary>
    [ObservableProperty]
    private string selectedLanguage = "Python";

    /// <summary>剩餘時間不足 5 分鐘 (計時器轉為警示色)</summary>
    [ObservableProperty]
    private bool isTimeLow;

    /// <summary>顯示剩餘時間；關閉倒數計時器時，最後 5 分鐘仍會出現，避免考試無預警結束</summary>
    [ObservableProperty]
    private bool isTimerVisible = true;

    /// <summary>本場考試的設定 (開始時讀取，考試途中不變)</summary>
    private AppSettings _examSettings = new();

    /// <summary>最近一次判題為正確 (狀態文字顯示綠色)</summary>
    [ObservableProperty]
    private bool isJudgeOk;

    /// <summary>最近一次判題為錯誤 / 無法判題 (狀態文字顯示紅色)</summary>
    [ObservableProperty]
    private bool isJudgeFail;

    /// <summary>答對題數</summary>
    [ObservableProperty]
    private int correctCount = 0;

    /// <summary>答對百分比</summary>
    [ObservableProperty]
    private int scorePercent = 0;

    /// <summary>考試是否完成</summary>
    [ObservableProperty]
    private bool isExamFinished = false;

    /// <summary>AI 問題</summary>
    [ObservableProperty]
    private string aiQuestion = string.Empty;

    /// <summary>AI 回答</summary>
    [ObservableProperty]
    private string aiAnswer = string.Empty;

    /// <summary>AI 分析</summary>
    [ObservableProperty]
    private string aiAnalysis = string.Empty;

    /// <summary>AI 忙碌中</summary>
    [ObservableProperty]
    private bool isAiBusy = false;

    /// <summary>AI 可用</summary>
    [ObservableProperty]
    private bool isAiNotBusy = true;

    /// <summary>上次提交程式</summary>
    [ObservableProperty]
    private string lastSubmittedCode = string.Empty;

    /// <summary>上次題目描述</summary>
    [ObservableProperty]
    private string lastProblemDescription = string.Empty;

    /// <summary>考試標題</summary>
    [ObservableProperty]
    private string examTitle = LocalizationService.T("ExamDefaultTitle");

    /// <summary>可修改的考試類型（考前卡片用）</summary>
    [ObservableProperty]
    private string editableExamType = "TQC";

    /// <summary>可修改的考試時間分鐘數（考前卡片用）</summary>
    [ObservableProperty]
    private int editableExamDurationMinutes = 60;

    /// <summary>考試卡片資訊</summary>
    [ObservableProperty]
    private ExamCard? selectedExamCard;

    /// <summary>目前考試種類的介紹說明 (取自 catalog.db)</summary>
    [ObservableProperty]
    private string examDescription = string.Empty;

    /// <summary>考試開始時間</summary>
    private DateTime _examStartTime;

    /// <summary>開始時剩餘秒數</summary>
    private int _examStartSeconds = 0;

    /// <summary>花費時間文字</summary>
    [ObservableProperty]
    private string elapsedTimeText = string.Format(LocalizationService.T("ElapsedTimeFmt"), 0, 0);

    /// <summary>分數等級</summary>
    [ObservableProperty]
    private string scoreGrade = LocalizationService.T("GradeNotStarted");

    /// <summary>最近一次提交的判題狀態</summary>
    [ObservableProperty]
    private string lastSubmissionStatusText = LocalizationService.T("JudgeNotSubmitted");

    /// <summary>最近一次提交的判題細節</summary>
    [ObservableProperty]
    private string lastSubmissionDetailText = string.Empty;

    /// <summary>ExamViewModel 建構子</summary>
    public ExamViewModel()
    {
        _dbContext = new ExamDbContext();
        _problemRepo = new ProblemRepository(_dbContext);
        _testCaseRepo = new TestCaseRepository(_dbContext);
        _submissionRepo = new UserSubmissionRepository(_dbContext);

        ExamTypes = new ObservableCollection<string>
        {
            "TQC",
            "CPE",
            "Leetcode"
        };

        Languages = new ObservableCollection<string>(EditorLanguages.All);

        var settings = _settingsService.Load();
        if (Languages.Contains(settings.DefaultLanguage))
        {
            SelectedLanguage = settings.DefaultLanguage;
        }
        Workspace.Reset(SelectedLanguage);
        EditableQuestionCount = settings.QuestionsPerExam;
    }

    /// <summary>釋放資源（DbContext、計時器等）</summary>
    public void Dispose()
    {
        if (_isDisposed) return;
        _isDisposed = true;

        // 讓進行中的倒數與判題失效，否則會在釋放後繼續開始考試或使用已釋放的 DbContext
        _prepareVersion++;
        _examSession++;
        _aiCts.Cancel();

        // 停止並釋放計時器（Avalonia DispatcherTimer 無 Dispose 方法）
        _examTimer?.Stop();
        _examTimer = null;

        // 釋放 DbContext
        _dbContext?.Dispose();
        _dbContext = null;

        // 釋放 CodeJudgeService 的工作目錄
        _judgeService?.Dispose();

        GC.SuppressFinalize(this);
    }

    /// <summary>開始考試命令</summary>
    [RelayCommand]
    public async Task StartExam()
    {
        if (EditableQuestionCount <= 0)
        {
            OutputResult = LocalizationService.T("ExamPickCount");
            return;
        }

        await PrepareAndStartExamAsync(EditableExamDurationMinutes, EditableExamType, EditableQuestionCount);
    }

    /// <summary>從卡片啟動考試 - 由 HomeView 佥單</summary>
    public async Task StartExamFromCardAsync(ExamCard card)
    {
        SelectedExamCard = card;
        ExamTitle = card.Title;
        ExamType = card.ExamType;
        ExamDurationMinutes = card.DurationMinutes;
        IsExamActive = false;
        IsExamFinished = false;
        IsPreparingExam = false;
        OutputResult = string.Empty;
        LastSubmittedCode = string.Empty;
        LastProblemDescription = string.Empty;
        LastSubmissionStatusText = LocalizationService.T("JudgeNotSubmitted");
        LastSubmissionDetailText = string.Empty;
        CurrentProblem = null;
        CurrentTestCases = new ObservableCollection<TestCase>();

        // 考試種類選單由題庫動態組成 (不限於內建的 TQC / CPE / Leetcode)，
        // 否則卡片的種類不在選單內時，下拉選單會把 EditableExamType 清成 null
        var counts = await ExamDbContext.QueryAsync(db => new ProblemRepository(db).GetActiveCountByExamTypeAsync());
        foreach (var type in counts.Keys.Append(card.ExamType))
        {
            if (!string.IsNullOrWhiteSpace(type) && !ExamTypes.Contains(type))
            {
                ExamTypes.Add(type);
            }
        }

        // 設定可修改屬性爲預設值
        EditableExamType = card.ExamType;
        EditableExamDurationMinutes = card.DurationMinutes;
        EditableQuestionCount = Math.Max(1, card.QuestionCount);

        await LoadQuestionBankInfoAsync(card.ExamType);
        await LoadExamDescriptionAsync(card.ExamType);
        if (AvailableQuestionCount > 0)
        {
            EditableQuestionCount = Math.Min(EditableQuestionCount, AvailableQuestionCount);
        }
        RefreshPanelVisibility();
    }

    /// <summary>程式碼試跑 - 使用示例測資立即執行</summary>
    [RelayCommand]
    public async Task RunCodeAsync()
    {
        // 判題中不可試跑：試跑結束會把 IsJudging 改回 false，讓使用者在判題途中跳題而記錯題目
        if (IsJudging)
        {
            return;
        }

        if (!IsExamActive || CurrentProblem == null)
        {
            OutputResult = LocalizationService.T("ExamNotStarted");
            return;
        }

        if (string.IsNullOrWhiteSpace(UserCode))
        {
            OutputResult = LocalizationService.T("RunNeedCode");
            return;
        }

        var session = _examSession;
        var language = SelectedLanguage;
        IsJudging = true;
        try
        {
            // input.txt 有內容時以它作為輸入 (自訂測資)，否則使用第一筆示例測資
            var useCustomInput = !string.IsNullOrWhiteSpace(Workspace.InputText);
            var sampleCase = useCustomInput ? null : CurrentTestCases.FirstOrDefault();
            var sampleInput = useCustomInput ? Workspace.InputText : sampleCase?.Input ?? string.Empty;
            OutputResult = LocalizationService.T("Running");
            var actual = await _judgeService.ExecuteAsync(language, UserCode, sampleInput, Workspace.ExtraFiles);
            if (session != _examSession)
            {
                return;
            }

            var output = new System.Text.StringBuilder();
            output.AppendLine("Run Result");
            output.AppendLine($"Language: {language}");
            if (useCustomInput)
            {
                output.AppendLine("Input source: input.txt");
            }
            output.AppendLine($"Input: {(string.IsNullOrEmpty(sampleInput) ? "(empty)" : sampleInput)}");
            output.AppendLine($"Actual: {actual}");

            if (sampleCase != null)
            {
                var passed = _judgeService.CompareOutput(actual, sampleCase.ExpectedOutput);
                output.AppendLine($"Expected: {sampleCase.ExpectedOutput}");
                output.AppendLine(passed ? "Status: OK" : "Status: WA");
            }

            OutputResult = output.ToString();
        }
        catch (Exception ex)
        {
            LoggerService.LogError("程式碼試跑失敗", ex);
            if (session == _examSession)
            {
                OutputResult = string.Format(LocalizationService.T("RunFailedFmt"), ex.Message);
            }
        }
        finally
        {
            if (session == _examSession)
            {
                IsJudging = false;
            }
        }
    }

    /// <summary>考前準備流程 - 顯示倒數後開始考試</summary>
    [RelayCommand]
    public void CancelExamSetup()
    {
        // 讓進行中的倒數失效，否則倒數結束後考試仍會在背景開始
        _prepareVersion++;
        IsPreparingExam = false;
        IsExamFinished = false;
        SelectedExamCard = null;
        OutputResult = string.Empty;
        RequestHomeNavigation?.Invoke();
    }

    /// <summary>倒數流程版本號 (取消時遞增，使舊的倒數失效)</summary>
    private int _prepareVersion;

    /// <summary>
    /// 考試場次編號：考試開始、結束與釋放時遞增。試跑與判題開始時先記下，
    /// 完成時若已不同，代表結果屬於先前的考試，必須整筆丟棄，不可計入目前的題目
    /// </summary>
    private int _examSession;

    /// <summary>考前準備流程 - 顯示倒數後開始考試</summary>
    private async Task PrepareAndStartExamAsync(int examDurationMinutes, string examType, int requestedQuestionCount)
    {
        if (IsPreparingExam || IsExamActive)
        {
            return;
        }

        // 先標記準備中再查詢題庫：查詢期間使用者可能再按一次開始，或取消、離開頁面
        var version = ++_prepareVersion;
        PreparationSeconds = 3;
        IsPreparingExam = true;

        if (AvailableQuestionCount == 0)
        {
            await LoadQuestionBankInfoAsync(examType);
            if (version != _prepareVersion)
            {
                return;
            }
        }

        if (AvailableQuestionCount == 0)
        {
            IsPreparingExam = false;
            OutputResult = LocalizationService.T("ExamNoBank");
            return;
        }

        EditableQuestionCount = Math.Max(1, Math.Min(requestedQuestionCount, AvailableQuestionCount));
        for (var i = 3; i >= 1; i--)
        {
            PreparationSeconds = i;
            await Task.Delay(1000);
            if (version != _prepareVersion)
            {
                return;
            }
        }

        // 維持 IsPreparingExam 直到考試真正開始，避免載入題目期間被重複觸發而開出兩場考試
        try
        {
            await StartExamAsync(examDurationMinutes, examType, EditableQuestionCount);
        }
        catch (Exception ex)
        {
            LoggerService.LogError("開始考試失敗", ex);
            OutputResult = string.Format(LocalizationService.T("ExamStartFailedFmt"), ex.Message);
        }
        finally
        {
            if (version == _prepareVersion)
            {
                IsPreparingExam = false;
            }
        }
    }

    /// <summary>開始考試 初始化計時器和題目</summary>
    public async Task StartExamAsync(int examDurationMinutes, string examType, int questionCount)
    {
        if (IsExamActive)
        {
            return;
        }

        // 載入該考照類型可出題的題目
        var version = _prepareVersion;
        var problems = await GetExamProblemsAsync(examType);
        if (version != _prepareVersion || IsExamActive)
        {
            // 查詢期間已取消、離開頁面，或另一次呼叫已開始考試
            return;
        }

        if (problems.Count == 0)
        {
            OutputResult = LocalizationService.T("ExamNoBank");
            IsExamActive = false;
            return;
        }

        _examSettings = _settingsService.Load();
        _examSession++;
        IsJudging = false;
        IsExamActive = true;
        IsExamFinished = false;
        RemainingSeconds = examDurationMinutes * 60;
        _examStartSeconds = RemainingSeconds; // 記錄開始時的剩餘秒數
        _examStartTime = DateTime.Now; // 記錄開始時間
        IsTimerVisible = _examSettings.EnableCountdown || IsTimeLow;
        AnsweredCount = 0;
        CorrectCount = 0;
        CurrentProblemNumber = 0;
        ProblemCountText = "0/0";
        AiQuestion = string.Empty;
        AiAnswer = string.Empty;
        AiAnalysis = string.Empty;
        LastSubmittedCode = string.Empty;
        LastProblemDescription = string.Empty;
        LastSubmissionStatusText = LocalizationService.T("ExamInProgress");
        LastSubmissionDetailText = string.Empty;
        IsJudgeOk = false;
        IsJudgeFail = false;

        // 根據設定限制題數
        TotalProblems = Math.Max(1, Math.Min(questionCount, problems.Count));

        _remainingProblems = PickProblems(problems, TotalProblems, _examSettings.Difficulty, _examSettings.ShuffleQuestions, _random);

        // 設定本次考試題目集合供結算畫面顯示
        ExamProblems = new ObservableCollection<Problem>(_remainingProblems);

        // 初始化提交記錄集合
        ExamSubmissions = new ObservableCollection<UserSubmission>();

        // 隨機取得下一題
        await SelectNextProblemAsync();

        // 啟動計時器 — 先建立並註冊事件，再啟動以避免邊界條件
        _examTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _examTimer.Tick += (_, _) =>
        {
            RemainingSeconds = Math.Max(0, RemainingSeconds - 1);
            if (RemainingSeconds == 0)
            {
                EndExamCommand.Execute(null);
            }
        };
        _examTimer.Start();
    }

    /// <summary>
    /// 隨機抽出本場題目：指定難度的題目優先，不足時以其他難度補滿。
    /// 關閉隨機排序時仍是隨機抽題 (否則每次都只會考到前幾題)，但依題目代碼順序出題
    /// </summary>
    public static List<Problem> PickProblems(IEnumerable<Problem> problems, int count, string difficulty, bool shuffle, Random random)
    {
        var level = difficulty switch { "簡單" => 1, "中等" => 2, "困難" => 3, _ => 0 };
        var picked = problems
            .OrderBy(p => level == 0 || p.Difficulty == level ? 0 : 1)
            .ThenBy(_ => random.Next())
            .Take(count);
        return (shuffle ? picked : picked.OrderBy(p => p.ProblemCode, StringComparer.OrdinalIgnoreCase)).ToList();
    }

    /// <summary>取出下一題 (順序已在開始考試時決定)</summary>
    private async Task SelectNextProblemAsync()
    {
        if (_remainingProblems.Count == 0)
        {
            EndExamCommand.Execute(null);
            return;
        }

        CurrentProblem = _remainingProblems[0];
        _remainingProblems.RemoveAt(0);

        // 更新當前題數與格式化文字 (以已出題數計算，跳過的題目也會前進)
        CurrentProblemNumber = TotalProblems - _remainingProblems.Count;
        ProblemCountText = $"{CurrentProblemNumber}/{TotalProblems}";

        // 載入該題的示例測試案例
        var testCases = await _testCaseRepo.GetExamplesByProblemIdAsync(CurrentProblem.ProblemId);
        CurrentTestCases = new ObservableCollection<TestCase>(testCases);

        // 換題時重設工作區 (回到範例程式，移除上一題的自訂檔案)
        Workspace.Reset(SelectedLanguage);
        OutputResult = string.Empty;
    }

    /// <summary>提交答案 進行自動判題</summary>
    [RelayCommand]
    public async Task SubmitAnswerAsync()
    {
        if (CurrentProblem == null || IsJudging) return;

        var session = _examSession;
        IsJudging = true;
        try
        {
            // 判題期間使用者仍可編輯或切換語言，先固定本次送出的內容
            var language = SelectedLanguage;
            var submittedCode = UserCode;
            var extraFiles = Workspace.ExtraFiles;
            var problem = CurrentProblem;

            // 取得所有測試案例(含隱藏)
            var testCases = await _testCaseRepo.GetByProblemIdAsync(problem.ProblemId);

            bool isCorrect;
            string statusText;
            string detailText;
            var output = new System.Text.StringBuilder();

            if (testCases.Count == 0)
            {
                // 題目沒有任何測試資料時，無從驗證程式碼是否正確，
                // 不可視為「通過」，避免無測資的題目被誤判為正確。
                isCorrect = false;
                statusText = LocalizationService.T("JudgeUnavailable");
                detailText = string.Format(LocalizationService.T("JudgeNoTestCasesFmt"), problem.ProblemCode);
                output.AppendLine(statusText);
                output.AppendLine(detailText);
            }
            else
            {
                string? firstFailureDetail = null;
                var caseIndex = 0;
                isCorrect = true;

                // 只編譯一次，再逐筆測資執行
                await using var program = await _judgeService.PrepareAsync(language, submittedCode, extraFiles);
                foreach (var testCase in testCases)
                {
                    caseIndex++;
                    var actual = await program.RunAsync(testCase.Input);

                    // 判題途中考試已結束 (時間到 / 手動結束) 或換了一場：結果作廢，剩下的測資也不必再跑
                    if (session != _examSession)
                    {
                        return;
                    }

                    var passed = _judgeService.CompareOutput(actual, testCase.ExpectedOutput);
                    if (!passed)
                    {
                        isCorrect = false;
                        if (firstFailureDetail == null)
                        {
                            firstFailureDetail = $"{string.Format(LocalizationService.T("JudgeCaseFailedFmt"), caseIndex)}\nInput: {testCase.Input}\nExpected: {testCase.ExpectedOutput}\nActual: {actual}";
                        }
                    }

                    if (testCase.IsExample)
                    {
                        output.AppendLine($"Input: {testCase.Input}");
                        output.AppendLine($"Expected: {testCase.ExpectedOutput}");
                        output.AppendLine($"Actual: {actual}");
                        output.AppendLine(passed ? "Result: OK" : "Result: WA");
                        output.AppendLine("---");
                    }
                }

                statusText = LocalizationService.T(isCorrect ? "JudgeCorrect" : "JudgeWrong");
                detailText = isCorrect
                    ? string.Format(LocalizationService.T("JudgeAllPassedFmt"), problem.ProblemCode, testCases.Count)
                    : firstFailureDetail ?? string.Format(LocalizationService.T("JudgeNoDetailFmt"), problem.ProblemCode);

                output.Insert(0, $"{statusText}\n");
                if (!isCorrect)
                {
                    output.AppendLine();
                    output.AppendLine(detailText);
                }
            }

            // 關閉「作答後立即顯示答案」時，對錯與細節留到結算畫面才看得到
            var showResult = _examSettings.ShowAnswerOnSubmit;
            LastSubmissionStatusText = showResult ? statusText : LocalizationService.T("JudgeSubmittedHidden");
            LastSubmissionDetailText = showResult ? detailText : string.Empty;
            IsJudgeOk = showResult && isCorrect;
            IsJudgeFail = showResult && !isCorrect;
            if (isCorrect)
            {
                CorrectCount++;
            }

            // 記錄提交
            var submission = new UserSubmission
            {
                ProblemId = problem.ProblemId,
                UserCode = submittedCode,
                IsCorrect = isCorrect,
                OutputResult = output.ToString().Trim(),
                SubmittedAt = DateTime.Now
            };

            // 只以 ProblemId 存檔：題目實體來自另一個 DbContext，若先掛上導覽屬性，
            // Add 會把題目也當成新資料寫入而造成主鍵衝突
            await _submissionRepo.SubmitAsync(submission);

            // 存檔後脫離追蹤，再掛上題目供結算畫面顯示 (之後的 SaveChanges 不會再碰到它)
            _dbContext?.Entry(submission).State = Microsoft.EntityFrameworkCore.EntityState.Detached;
            submission.Problem = problem;
            // 將提交加入本次考試的提交清單（放在最前面）
            ExamSubmissions.Insert(0, submission);
            AnsweredCount++;
            LastSubmittedCode = submittedCode;
            LastProblemDescription = problem.Description;

            if (IsExamActive)
            {
                await SelectNextProblemAsync();
            }
        }
        catch (Exception ex)
        {
            LoggerService.LogError("提交答案失敗", ex);
            if (session == _examSession)
            {
                OutputResult = string.Format(LocalizationService.T("JudgeFailedFmt"), ex.Message);
                IsJudgeOk = false;
                IsJudgeFail = true;
            }
        }
        finally
        {
            // 場次已換時 IsJudging 屬於新的考試，不可由舊的判題改動
            if (session == _examSession)
            {
                IsJudging = false;
            }
        }
    }

    /// <summary>跳過當前題目</summary>
    [RelayCommand]
    public async Task SkipProblem()
    {
        // 判題中不可跳題，避免判題結果記到下一題
        if (IsJudging || !IsExamActive)
        {
            return;
        }

        await SelectNextProblemAsync();
    }

    /// <summary>結束考試</summary>
    [RelayCommand]
    public void EndExam()
    {
        // 計時器歸零與手動結束可能同時觸發，只處理一次
        if (!IsExamActive)
        {
            return;
        }

        // 立即停止計時器，避免多餘觸發
        _examTimer?.Stop();

        // 進行中的判題結果作廢 (見 _examSession)
        _examSession++;
        IsJudging = false;
        IsExamActive = false;
        IsExamFinished = true;
        CurrentProblem = null;
        CurrentTestCases = new ObservableCollection<TestCase>();

        // 計算花費時間
        var elapsedSeconds = _examStartSeconds - RemainingSeconds;
        var minutes = elapsedSeconds / 60;
        var seconds = elapsedSeconds % 60;
        ElapsedTimeText = string.Format(LocalizationService.T("ElapsedTimeFmt"), minutes, seconds);

        // 計算分數等級
        CalculateScoreGrade();

        var resultViewModel = new ExamResultViewModel();
        resultViewModel.LoadFromExam(this);
        RequestResultNavigation?.Invoke(resultViewModel);

        // TODO: 導向成績評測畫面
        Debug.WriteLine($"考試結束 答對: {AnsweredCount}/{TotalProblems}");
    }

    /// <summary>計算分數等級</summary>
    private void CalculateScoreGrade()
    {
        if (TotalProblems == 0)
        {
            ScoreGrade = LocalizationService.T("GradeNotStarted");
            return;
        }

        int percent = ScorePercent;
        ScoreGrade = LocalizationService.T(percent switch
        {
            >= 90 => "GradeExcellent",
            >= 80 => "GradeGood",
            >= 70 => "GradePass",
            >= 60 => "GradeWeak",
            _ => "GradePoor"
        });
    }

    /// <summary>AI 問答</summary>
    [RelayCommand]
    public async Task AskAiAsync()
    {
        if (string.IsNullOrWhiteSpace(AiQuestion))
        {
            return;
        }

        IsAiBusy = true;
        try
        {
            AiAnswer = await _ollamaService.AskAsync(AiQuestion, _aiCts.Token);
        }
        catch (OperationCanceledException)
        {
            // 已離開考試頁
        }
        finally
        {
            IsAiBusy = false;
        }
    }

    /// <summary>AI 程式碼分析</summary>
    [RelayCommand]
    public async Task AnalyzeCodeAsync()
    {
        if (string.IsNullOrWhiteSpace(LastSubmittedCode))
        {
            AiAnalysis = LocalizationService.T("AiNoCode");
            return;
        }

        IsAiBusy = true;
        try
        {
            AiAnalysis = await _ollamaService.AnalyzeCodeAsync(LastSubmittedCode, LastProblemDescription, _aiCts.Token);
        }
        catch (OperationCanceledException)
        {
            // 已離開考試頁
        }
        finally
        {
            IsAiBusy = false;
        }
    }

    /// <summary>更新剩餘時間文字</summary>
    partial void OnRemainingSecondsChanged(int value)
    {
        var minutes = value / 60;
        var seconds = value % 60;
        RemainingTimeText = $"{minutes:D2}:{seconds:D2}";
        IsTimeLow = IsExamActive && value <= 300;
        IsTimerVisible = _examSettings.EnableCountdown || IsTimeLow;
    }

    /// <summary>更新考試狀態旗標</summary>
    partial void OnIsExamActiveChanged(bool value)
    {
        IsExamInactive = !value;
        RefreshPanelVisibility();
    }

    /// <summary>更新準備倒數狀態</summary>
    partial void OnIsPreparingExamChanged(bool value)
    {
        RefreshPanelVisibility();
    }

    /// <summary>更新考試完成狀態</summary>
    partial void OnIsExamFinishedChanged(bool value)
    {
        RefreshPanelVisibility();
    }

    /// <summary>更新判題狀態</summary>
    partial void OnIsJudgingChanged(bool value)
    {
        IsNotJudging = !value;
    }

    /// <summary>更新 AI 狀態</summary>
    partial void OnIsAiBusyChanged(bool value)
    {
        IsAiNotBusy = !value;
    }

    /// <summary>更新答對率</summary>
    partial void OnCorrectCountChanged(int value)
    {
        ScorePercent = TotalProblems == 0 ? 0 : (int)Math.Round((double)value * 100 / TotalProblems);
    }

    /// <summary>更新答對率</summary>
    partial void OnTotalProblemsChanged(int value)
    {
        ScorePercent = value == 0 ? 0 : (int)Math.Round((double)CorrectCount * 100 / value);
    }

    /// <summary>更新考試時間預覽</summary>
    partial void OnExamDurationMinutesChanged(int value)
    {
        ExamTimerPreviewText = $"{Math.Max(0, value):D2}:00";
    }

    /// <summary>語言改變時更新主要程式檔 (檔名 / 範例程式 / 語法著色)</summary>
    partial void OnSelectedLanguageChanged(string value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            Workspace.SetLanguage(value);
        }
    }

    /// <summary>更新考試類型時同步題庫資訊與不供選擇的考試類型</summary>
    partial void OnEditableExamTypeChanged(string value)
    {
        // 下拉選單重建項目時可能短暫寫回 null，忽略之
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        ExamType = value;
        _ = LoadQuestionBankInfoAsync(value);
        _ = LoadExamDescriptionAsync(value);
    }

    /// <summary>載入指定考試種類的介紹說明，若 catalog.db 已有相關說明則直接顯示</summary>
    public async Task LoadExamDescriptionAsync(string examType)
    {
        try
        {
            using var catalogContext = new ExamCatalogDbContext();
            var categoryRepo = new ExamCategoryRepository(catalogContext);
            var category = await categoryRepo.GetByExamTypeAsync(examType);

            if (category != null && !string.IsNullOrWhiteSpace(category.Description))
            {
                ExamDescription = ExamCategoryRepository.DisplayDescription(category);
            }
            else if (!string.IsNullOrWhiteSpace(SelectedExamCard?.Description))
            {
                // catalog 無資料時，沿用點擊卡片帶入的說明
                ExamDescription = SelectedExamCard!.Description;
            }
            else
            {
                ExamDescription = string.Empty;
            }
        }
        catch (Exception ex)
        {
            LoggerService.LogError("載入考試種類說明失敗", ex);
        }
    }

    /// <summary>更新可修改考試時間時同步預覽文字</summary>
    partial void OnEditableExamDurationMinutesChanged(int value)
    {
        ExamDurationMinutes = value;
        ExamTimerPreviewText = $"{Math.Max(0, value):D2}:00";
    }

    /// <summary>載入指定考試類型的題庫數量</summary>
    public async Task LoadQuestionBankInfoAsync(string examType)
    {
        // 快速切換考試種類時，只採用最後一次查詢的結果
        var version = ++_bankInfoVersion;
        try
        {
            var problems = await GetExamProblemsAsync(examType);
            if (version == _bankInfoVersion)
            {
                AvailableQuestionCount = problems.Count;
            }
        }
        catch (Exception ex)
        {
            LoggerService.LogError("載入題庫數量失敗", ex);
            if (version == _bankInfoVersion)
            {
                AvailableQuestionCount = 0;
            }
        }
    }

    /// <summary>題庫數量查詢的版本號 (丟棄過期結果)</summary>
    private int _bankInfoVersion;

    /// <summary>
    /// 取得指定考試類型可出題的題目：沒有任何測試資料的題目無法自動判題，優先排除；
    /// 若整個題庫都沒有測資則保留原清單 (交卷時會顯示「無法判題」)
    /// </summary>
    private static Task<List<Problem>> GetExamProblemsAsync(string examType) =>
        // 每次查詢使用獨立的 DbContext：切換考試種類會在背景觸發查詢，
        // 與開考流程共用同一個 DbContext 會因「同時進行兩個操作」而丟出例外，導致無法開始考試
        ExamDbContext.QueryAsync(async db =>
        {
            var problems = await new ProblemRepository(db).GetByExamTypeAsync(examType);
            var judgeableIds = await new TestCaseRepository(db).GetProblemIdsWithTestCasesAsync();
            var judgeable = problems.Where(p => judgeableIds.Contains(p.ProblemId)).ToList();
            return judgeable.Count > 0 ? judgeable : problems;
        });

    /// <summary>題庫數量變動時限制可選題數</summary>
    partial void OnAvailableQuestionCountChanged(int value)
    {
        if (value <= 0)
        {
            EditableQuestionCount = 0;
            return;
        }

        if (EditableQuestionCount <= 0 || EditableQuestionCount > value)
        {
            EditableQuestionCount = value;
        }
    }

    /// <summary>同步面板可見狀態</summary>
    private void RefreshPanelVisibility()
    {
        IsPreExamVisible = !IsExamActive && !IsExamFinished && !IsPreparingExam;
    }
}