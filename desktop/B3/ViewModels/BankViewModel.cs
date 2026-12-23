using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using B3.Data;
using B3.Localization;
using B3.Models;
using B3.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace B3.ViewModels;

/// <summary>
/// 已載入題庫ViewModel - 題庫統計與列表
/// </summary>
public partial class BankViewModel : ViewModelBase, IDisposable
{
    private readonly ExamDbContext _dbContext = new();
    private readonly ProblemRepository _problemRepo;
    private readonly UserSubmissionRepository _submissionRepo;
    private readonly ProblemImportService _importService = new();
    private MainWindowViewModel? _mainViewModel;
    private bool _isDisposed;

    /// <summary>同一個 DbContext 不能同時執行兩個查詢 (例如載入中按「同步更新」)，以此排隊</summary>
    private readonly System.Threading.SemaphoreSlim _dbGate = new(1, 1);

    /// <summary>等待使用者確認刪除的題目 (不為 null 時顯示確認對話框)</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDeleteConfirmVisible))]
    private Problem? pendingDeleteProblem;

    public bool IsDeleteConfirmVisible => PendingDeleteProblem != null;

    /// <summary>題庫統計</summary>
    [ObservableProperty]
    private int loadedBankCount = 0;

    /// <summary>題目總數</summary>
    [ObservableProperty]
    private int totalQuestionCount = 0;

    /// <summary>已載入完成且沒有任何題目 (顯示新增題庫的引導)</summary>
    [ObservableProperty]
    private bool hasNoBanks;

    /// <summary>已作答題數</summary>
    [ObservableProperty]
    private int answeredQuestionCount = 0;

    /// <summary>整體正確率</summary>
    [ObservableProperty]
    private int accuracyPercent = 0;

    /// <summary>狀態訊息</summary>
    [ObservableProperty]
    private string statusMessage = string.Empty;

    /// <summary>題庫名稱搜尋關鍵字 (即時篩選官方題庫清單)</summary>
    [ObservableProperty]
    private string searchKeyword = string.Empty;

    /// <summary>未篩選的完整官方題庫清單</summary>
    private readonly System.Collections.Generic.List<BankItem> _allOfficialBanks = new();

    /// <summary>官方題庫清單</summary>
    [ObservableProperty]
    private ObservableCollection<BankItem> officialBanks = new();

    /// <summary>自訂題庫清單</summary>
    [ObservableProperty]
    private ObservableCollection<BankItem> customBanks = new();

    public BankViewModel()
    {
        _problemRepo = new ProblemRepository(_dbContext);
        _submissionRepo = new UserSubmissionRepository(_dbContext);
        OfficialBanks = new ObservableCollection<BankItem>();
        CustomBanks = new ObservableCollection<BankItem>();

        _ = LoadAsync();
    }

    public void SetMainViewModel(MainWindowViewModel mainViewModel)
    {
        _mainViewModel = mainViewModel;
    }

    /// <summary>釋放資源（DbContext、匯入Service、序列化閘門）</summary>
    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        // 不釋放 _dbGate：載入中的工作在 finally 仍會 Release，釋放後會丟出 ObjectDisposedException
        _dbContext.Dispose();
        _importService.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>重新整理</summary>
    [RelayCommand]
    public async Task RefreshAsync()
    {
        await LoadAsync();
    }

    /// <summary>新增題庫：前往匯入頁，由使用者自行選擇 CSV / XLS / XLSX 檔或貼上網址</summary>
    [RelayCommand]
    public void OpenImport() => _mainViewModel?.NavigateToPage("import");

    [RelayCommand]
    public void ToggleBankExpansion(BankItem? bank)
    {
        if (bank == null)
        {
            return;
        }

        bank.IsExpanded = !bank.IsExpanded;
    }

    /// <summary>要求刪除題目 - 先顯示確認對話框 (刪除會連同測試資料與作答紀錄一併移除，無法復原)</summary>
    [RelayCommand]
    public void DeleteProblem(Problem? problem)
    {
        PendingDeleteProblem = problem;
    }

    /// <summary>確認刪除</summary>
    [RelayCommand]
    public async Task ConfirmDeleteAsync()
    {
        var problem = PendingDeleteProblem;
        PendingDeleteProblem = null;
        if (problem == null)
        {
            return;
        }

        await _dbGate.WaitAsync();
        try
        {
            await _problemRepo.DeleteAsync(problem.ProblemId);
        }
        catch (Exception ex)
        {
            LoggerService.LogError("刪除題目失敗", ex);
            StatusMessage = string.Format(LocalizationService.T("DeleteFailedFmt"), ex.Message);
            return;
        }
        finally
        {
            _dbGate.Release();
        }

        StatusMessage = string.Format(LocalizationService.T("ProblemDeletedFmt"), problem.ProblemCode);
        await LoadAsync();
    }

    /// <summary>取消刪除</summary>
    [RelayCommand]
    public void CancelDelete()
    {
        PendingDeleteProblem = null;
    }

    [RelayCommand]
    public void EditProblem(Problem? problem)
    {
        if (problem == null || _mainViewModel == null)
        {
            return;
        }

        _mainViewModel.ShowImport(problem);
        StatusMessage = string.Format(LocalizationService.T("ProblemOpenedFmt"), problem.ProblemCode);
    }

    /// <summary>載入題庫統計</summary>
    private async Task LoadAsync()
    {
        List<Problem> problems;
        List<UserSubmission> submissions;
        await _dbGate.WaitAsync();
        try
        {
            problems = await _problemRepo.GetAllAsync();
            submissions = await _submissionRepo.GetAllAsync();
        }
        catch (Exception ex)
        {
            LoggerService.LogError("載入題庫統計失敗", ex);
            StatusMessage = string.Format(LocalizationService.T("LoadFailedFmt"), ex.Message);
            return;
        }
        finally
        {
            _dbGate.Release();
        }

        if (_isDisposed)
        {
            return;
        }

        TotalQuestionCount = problems.Count;
        HasNoBanks = problems.Count == 0;
        LoadedBankCount = problems.Select(p => p.ExamType).Distinct().Count();
        AnsweredQuestionCount = submissions.Count;
        AccuracyPercent = submissions.Count == 0
            ? 0
            : (int)Math.Round(submissions.Count(s => s.IsCorrect) * 100.0 / submissions.Count);
        StatusMessage = HasNoBanks
            ? LocalizationService.T("NoBanksTitle")
            : string.Format(LocalizationService.T("BankLoadedFmt"), TotalQuestionCount);

        _allOfficialBanks.Clear();
        foreach (var group in problems.GroupBy(p => p.ExamType))
        {
            var problemIds = group.Select(p => p.ProblemId).ToHashSet();
            var answered = submissions.Where(s => problemIds.Contains(s.ProblemId))
                .Select(s => s.ProblemId)
                .Distinct()
                .Count();
            var progress = group.Count() == 0 ? 0 : (int)Math.Round(answered * 100.0 / group.Count());
            var updated = group.Max(p => p.UpdatedAt).ToString("yyyy-MM-dd");
            var bank = new BankItem(
                string.Format(LocalizationService.T("BankTitleFmt"), group.Key),
                LocalizationService.T("BankInUse"),
                LocalizationService.T("BankOfficial"),
                group.Count(),
                updated,
                progress,
                ""
            )
            {
                Problems = new ObservableCollection<Problem>(group.OrderBy(p => p.ProblemCode))
            };

            _allOfficialBanks.Add(bank);
        }

        ApplyBankFilter();
    }

    partial void OnSearchKeywordChanged(string value) => ApplyBankFilter();

    /// <summary>依搜尋關鍵字篩選題庫清單 (比對題庫名稱，不分大小寫)</summary>
    private void ApplyBankFilter()
    {
        var keyword = SearchKeyword?.Trim() ?? string.Empty;
        OfficialBanks.Clear();
        foreach (var bank in _allOfficialBanks)
        {
            if (keyword.Length == 0 || bank.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                OfficialBanks.Add(bank);
            }
        }
    }
}

/// <summary>
/// 題庫項目
/// </summary>
public partial class BankItem : ObservableObject
{
    public BankItem(string title, string status, string source, int questionCount, string updatedDate, int progressPercent, string accentColor)
    {
        Title = title;
        Status = status;
        Source = source;
        QuestionCount = questionCount;
        UpdatedDate = updatedDate;
        ProgressPercent = progressPercent;
        AccentColor = accentColor;
    }

    public string Title { get; }
    public string Status { get; }
    public string Source { get; }
    public int QuestionCount { get; }
    public string UpdatedDate { get; }
    public int ProgressPercent { get; }
    public string AccentColor { get; }

    [ObservableProperty]
    private bool isExpanded;

    [ObservableProperty]
    private ObservableCollection<Problem> problems = new();
}
