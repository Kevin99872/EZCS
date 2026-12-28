using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using B3.Models;
using B3.Data;
using B3.Localization;
using B3.Services;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace B3.ViewModels;

/// <summary>
/// 題目列表ViewModel - 管理題目瀏覽和篩選
/// 職責: 與ProblemRepository通訊 提供題目列表 支援篩選排序
/// 綁定: View層 MainWindow 和 ProblemListView
/// </summary>
public partial class ProblemListViewModel : ViewModelBase, IDisposable
{
    private readonly ProblemRepository _problemRepo;
    private readonly CodeJudgeService _codeJudgeService = new();
    private ExamDbContext? _dbContext;
    private bool _isDisposed;

    private MainWindowViewModel? _mainVM;

    /// <summary>題目列表集合 與View綁定</summary>
    [ObservableProperty]
    private ObservableCollection<Problem> problems = new();

    /// <summary>選取的題目 用於顯示詳細</summary>
    [ObservableProperty]
    private Problem? selectedProblem;

    /// <summary>選取題目的測試資料 (選題時才讀取，不隨清單一次載入)</summary>
    [ObservableProperty]
    private List<TestCase> selectedTestCases = [];

    /// <summary>Code Space 工作區 (檔案清單 / 檔案管理 / 編輯內容) - 連結: CodeWorkspaceView</summary>
    public EditorWorkspace Workspace { get; } = new();

    /// <summary>執行狀態文字 (顯示於輸出區標題)</summary>
    [ObservableProperty]
    private string editorStatusText = string.Empty;

    /// <summary>是否正在執行程式 (執行中停用執行按鈕)</summary>
    [ObservableProperty]
    private bool isRunning;

    /// <summary>編譯器輸出文字（右下輸出）</summary>
    [ObservableProperty]
    private string compilerOutput = string.Empty;

    /// <summary>可選的解法語言</summary>
    [ObservableProperty]
    private ObservableCollection<string> availableLanguages = new();

    /// <summary>選擇的語言</summary>
    [ObservableProperty]
    private string selectedLanguage = "Python";

    /// <summary>考照類型篩選選項 - "All" 加上題庫中實際存在的類型 (動態產生，支援自行匯入的題庫)</summary>
    [ObservableProperty]
    private ObservableCollection<string> examTypeOptions = new() { "All" };

    /// <summary>篩選考照類型 All 或題庫中的類型</summary>
    [ObservableProperty]
    private string selectedExamType = "TQC";

    /// <summary>篩選難度 All/簡單/中等/困難</summary>
    [ObservableProperty]
    private string selectedDifficulty = "All";

    /// <summary>篩選題目狀態 Active/Draft等</summary>
    [ObservableProperty]
    private string selectedStatus = "Active";

    /// <summary>搜尋關鍵字</summary>
    [ObservableProperty]
    private string searchKeyword = string.Empty;

    /// <summary>是否正在載入</summary>
    [ObservableProperty]
    private bool isLoading = false;

    /// <summary>資料庫中完全沒有題目 (提示先匯入，而不是「從左側選擇題目」)</summary>
    [ObservableProperty]
    private bool hasNoProblems;

    public ProblemListViewModel()
    {
        _dbContext = new ExamDbContext();
        _problemRepo = new ProblemRepository(_dbContext);
        
        LoggerService.LogDebug("ProblemListViewModel 初始化...");
        AvailableLanguages = new ObservableCollection<string>(EditorLanguages.All);
        Workspace.Reset(SelectedLanguage);
        _ = LoadProblemsAsync();
    }

    /// <summary>釋放資源（DbContext、CodeJudgeService 等）</summary>
    public void Dispose()
    {
        if (_isDisposed) return;
        _isDisposed = true;

        _dbContext?.Dispose();
        _dbContext = null;
        _codeJudgeService?.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>設定父視窗 ViewModel 以便導航</summary>
    public void SetMainViewModel(MainWindowViewModel mainVM)
    {
        _mainVM = mainVM;
    }

    /// <summary>開始練習所選題目</summary>
    [RelayCommand]
    public async System.Threading.Tasks.Task StartPracticeAsync()
    {
        if (SelectedProblem == null)
        {
            LoggerService.LogWarning("未選取題目，無法開始練習");
            return;
        }

        if (_mainVM == null)
        {
            LoggerService.LogWarning("MainWindowViewModel 未設定，無法導航到考試");
            return;
        }

        var examVM = new ExamViewModel();
        examVM.CurrentProblem = SelectedProblem;
        _mainVM.CurrentView = examVM;
        await System.Threading.Tasks.Task.CompletedTask;
    }

    /// <summary>
    /// 直接對某題開始練習（供清單按鈕使用）
    /// </summary>
    [RelayCommand]
    public async System.Threading.Tasks.Task StartPracticeProblemAsync(Problem problem)
    {
        if (problem == null)
        {
            LoggerService.LogWarning("未提供題目參數，無法開始練習");
            return;
        }

        SelectedProblem = problem;
        await StartPracticeAsync();
    }

    /// <summary>初始化 載入所有題目</summary>
    public async Task InitializeAsync()
    {
        await LoadProblemsAsync();
    }

    /// <summary>資料庫中的全部題目 (只在載入 / 重新整理時查詢一次，篩選在記憶體進行)</summary>
    private List<Problem> _allProblems = new();

    /// <summary>上一個載入到編輯器的題目，重新選回同一題時不重設程式碼</summary>
    private int? _workspaceProblemId;

    /// <summary>
    /// 從資料庫載入題目後套用篩選。
    /// 篩選條件改變時只重新篩選，不再查詢資料庫：
    /// 舊做法每次按鍵都對同一個 DbContext 發出查詢，前一個查詢未完成時會丟出例外，清單停在舊結果
    /// </summary>
    public async Task LoadProblemsAsync()
    {
        IsLoading = true;
        try
        {
            // 依建立順序排列 (同一份題庫的題目會排在一起)
            _allProblems = await ExamDbContext.QueryAsync(async db =>
                (await new ProblemRepository(db).GetAllSummaryAsync()).OrderBy(p => p.ProblemId).ToList());
            HasNoProblems = _allProblems.Count == 0;

            // 依題庫內容補齊考照類型選項 (只新增不移除，避免打斷目前的選取)
            foreach (var type in _allProblems.Select(p => p.ExamType).Distinct().OrderBy(t => t))
            {
                if (!string.IsNullOrWhiteSpace(type) && !ExamTypeOptions.Contains(type))
                {
                    ExamTypeOptions.Add(type);
                }
            }

            // 預設的 TQC 不存在時 (含完全沒有題目) 改顯示全部，避免一進頁面就是空清單或空白的下拉選單 (變更會觸發 ApplyFilter)
            if (SelectedExamType == "TQC" && _allProblems.All(p => p.ExamType != "TQC"))
            {
                SelectedExamType = "All";
                return;
            }

            ApplyFilter();
        }
        catch (Exception ex)
        {
            LoggerService.LogError("載入題目失敗", ex);
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>依目前條件篩選題目，並盡量保留原本的選取</summary>
    private void ApplyFilter()
    {
        IEnumerable<Problem> query = _allProblems;

        // 按考照類型篩選
        if (!string.IsNullOrEmpty(SelectedExamType) && SelectedExamType != "All")
        {
            query = query.Where(p => p.ExamType == SelectedExamType);
        }

        // 按狀態篩選
        if (!string.IsNullOrEmpty(SelectedStatus) && SelectedStatus != "All")
        {
            query = query.Where(p => p.Status == SelectedStatus);
        }

        // 按難度篩選 (All, 簡單=1, 中等=2, 困難=3)
        var diff = SelectedDifficulty switch
        {
            "簡單" => 1,
            "中等" => 2,
            "困難" => 3,
            _ => -1
        };
        if (diff > 0)
        {
            query = query.Where(p => p.Difficulty == diff);
        }

        // 按關鍵字搜尋 (題號或標題，不分大小寫)
        var keyword = SearchKeyword?.Trim();
        if (!string.IsNullOrEmpty(keyword))
        {
            query = query.Where(p => p.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                                  || p.ProblemCode.Contains(keyword, StringComparison.OrdinalIgnoreCase));
        }

        var selected = SelectedProblem;
        Problems = new ObservableCollection<Problem>(query);

        // 換清單後 ListBox 可能把選取清成 null；仍在清單中就選回去
        if (selected != null && Problems.Contains(selected))
        {
            SelectedProblem = selected;
        }
    }

    /// <summary>篩選條件變更時重新篩選</summary>
    partial void OnSelectedExamTypeChanged(string value)
    {
        // 下拉選單重建項目時可能短暫寫回 null，忽略之
        if (string.IsNullOrEmpty(value))
        {
            return;
        }

        ApplyFilter();
    }

    partial void OnSelectedDifficultyChanged(string value) => ApplyFilter();

    partial void OnSelectedStatusChanged(string value) => ApplyFilter();

    partial void OnSelectedProblemChanged(Problem? value)
    {
        // 清單重建造成的暫時 null，或重新選回同一題時，保留編輯中的程式碼
        if (value == null || value.ProblemId == _workspaceProblemId)
        {
            return;
        }

        // 選到新題目：載入其解法程式碼到編輯器（沒有則用範例程式），並清掉上一題的自訂檔案
        _workspaceProblemId = value.ProblemId;
        Workspace.Reset(SelectedLanguage, value.SolutionCode);
        CompilerOutput = string.Empty;
        EditorStatusText = string.Empty;
        SelectedTestCases = [];
        _ = LoadTestCasesAsync(value.ProblemId);
    }

    /// <summary>讀取選取題目的測試資料；讀取期間已改選其他題目時捨棄結果</summary>
    private async Task LoadTestCasesAsync(int problemId)
    {
        try
        {
            var testCases = await ExamDbContext.QueryAsync(db => new ProblemRepository(db).GetTestCasesAsync(problemId));
            if (_workspaceProblemId == problemId)
            {
                SelectedTestCases = testCases;
            }
        }
        catch (Exception ex)
        {
            LoggerService.LogError("載入測試資料失敗", ex);
        }
    }

    /// <summary>語言改變時更新主要程式檔 (檔名 / 範例程式 / 語法著色)</summary>
    partial void OnSelectedLanguageChanged(string value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            Workspace.SetLanguage(value);
        }
    }

    partial void OnSearchKeywordChanged(string value) => ApplyFilter();

    /// <summary>新增題目</summary>
    public async Task AddProblemAsync(Problem problem)
    {
        await _problemRepo.AddAsync(problem);
        await LoadProblemsAsync();
    }

    /// <summary>刪除題目</summary>
    public async Task DeleteProblemAsync(Problem problem)
    {
        // TODO: 確認對話框
        await _problemRepo.DeleteAsync(problem.ProblemId);
        await LoadProblemsAsync();
    }

    /// <summary>執行程式 - 以 input.txt 內容作為標準輸入，自訂檔案一併寫入工作目錄</summary>
    [RelayCommand]
    public async Task CompileAsync()
    {
        if (IsRunning)
        {
            return;
        }

        var source = Workspace.SourceCode;
        if (string.IsNullOrWhiteSpace(source))
        {
            CompilerOutput = LocalizationService.T("RunEmptyCode");
            EditorStatusText = LocalizationService.T("RunFailed");
            return;
        }

        IsRunning = true;
        var language = SelectedLanguage;
        var problemId = _workspaceProblemId;
        CompilerOutput = LocalizationService.T("Running");
        EditorStatusText = string.Format(LocalizationService.T("RunningLanguageFmt"), language);

        try
        {
            var output = await _codeJudgeService.ExecuteAsync(language, source, Workspace.InputText, Workspace.ExtraFiles);

            // 執行期間已改選其他題目：輸出屬於上一題，不顯示在新題目上
            if (_workspaceProblemId != problemId)
            {
                return;
            }

            CompilerOutput = string.IsNullOrWhiteSpace(output)
                ? LocalizationService.T("RunNoOutput")
                : output.Trim();

            EditorStatusText = string.Format(LocalizationService.T("RunDoneLanguageFmt"), language);
        }
        catch (Exception ex)
        {
            CompilerOutput = string.Format(LocalizationService.T("RunFailedFmt"), ex.Message);
            EditorStatusText = LocalizationService.T("RunFailed");
        }
        finally
        {
            IsRunning = false;
        }
    }

}