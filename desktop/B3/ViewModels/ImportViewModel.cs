using B3.Models;
using B3.Services;
using B3.Data;
using B3.Localization;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace B3.ViewModels;

/// <summary>
/// 匯入ViewModel - 題目單題輸入、批次表單預覽與匯入
/// 大量資料處理：預覽分頁顯示、驗證分塊進行並讓出 UI、匯入於背景小批次寫入，全程以進度條回報
/// </summary>
public partial class ImportViewModel : ViewModelBase, IDisposable
{
    /// <summary>預覽每頁列數 - 每列含 12 個輸入框，一次渲染過多會凍結畫面</summary>
    private const int PreviewPageSize = 50;

    /// <summary>每次在 UI 執行緒驗證的列數，驗證完一塊就讓出 UI 更新進度條</summary>
    private const int ValidationChunkSize = 500;

    /// <summary>驗證訊息區最多顯示的筆數</summary>
    private const int MaxDisplayedIssues = 100;

    private readonly ProblemImportService _importService = new();
    private readonly ProblemRepository _problemRepo;
    private ExamDbContext _dbContext = null!;

    /// <summary>表單匯入的全部列 (畫面只顯示目前頁)</summary>
    private readonly List<ProblemImportSpreadsheetRow> _allRows = new();
    private readonly DispatcherTimer _issueRefreshTimer;
    private CancellationTokenSource? _operationCts;
    private bool _suppressRowValidation;

    /// <summary>資料庫存取的序列化閘門 - 建構子的背景載入與編輯載入可能並發，
    /// EF Core 不允許同一個 DbContext 同時執行兩個操作</summary>
    private readonly SemaphoreSlim _dbGate = new(1, 1);

    private bool _isDisposed;

    [ObservableProperty]
    private string supportedFormats = "CSV / XLS / XLSX";

    [ObservableProperty]
    private string importStatusMessage = string.Empty;

    [ObservableProperty]
    private string spreadsheetFilePath = string.Empty;

    /// <summary>已選取的檔案 (可多個)；匯入時若尚未解析會重新讀取這些檔案</summary>
    private List<string> _selectedFiles = new();

    /// <summary>題目代碼已存在時是否覆蓋 (取消勾選則略過已存在的題目)</summary>
    [ObservableProperty]
    private bool overwriteExisting = true;

    /// <summary>從網址匯入 (例如 GitHub 上的題庫 CSV)</summary>
    [ObservableProperty]
    private string importUrl = string.Empty;

    [ObservableProperty]
    private string templateSpecification = string.Format(LocalizationService.T("ImportTemplateColumnsFmt"),
        "ProblemCode, ExamType, Title, Description, Difficulty, Status, SolutionLanguage, SolutionCode, OrderIndex, IsExample, TestInput, ExpectedOutput");

    [ObservableProperty]
    private string templateNotes = LocalizationService.T("ImportTemplateNotes");

    [ObservableProperty]
    private string singleProblemCode = string.Empty;

    [ObservableProperty]
    private string singleExamType = "TQC";

    [ObservableProperty]
    private string singleTitle = string.Empty;

    [ObservableProperty]
    private string singleDescription = string.Empty;

    [ObservableProperty]
    private int singleDifficulty = 1;

    [ObservableProperty]
    private string singleStatus = "Draft";

    [ObservableProperty]
    private string singleSolutionLanguage = "Python";

    [ObservableProperty]
    private string singleSolutionCode = string.Empty;

    [ObservableProperty]
    private ObservableCollection<ProblemImportTestCaseModel> singleTestCases = new();

    /// <summary>目前頁的預覽列</summary>
    [ObservableProperty]
    private ObservableCollection<ProblemImportSpreadsheetRow> previewRows = new();

    /// <summary>驗證訊息 (最多顯示 MaxDisplayedIssues 筆)</summary>
    [ObservableProperty]
    private ObservableCollection<ProblemImportValidationIssue> validationIssues = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool isBusy;

    public bool IsNotBusy => !IsBusy;

    /// <summary>進度條是否顯示</summary>
    [ObservableProperty]
    private bool isProgressVisible;

    /// <summary>進度百分比 (0~100)</summary>
    [ObservableProperty]
    private double progressValue;

    /// <summary>無法得知總量時 (例如解析檔案) 顯示不定進度</summary>
    [ObservableProperty]
    private bool isProgressIndeterminate;

    /// <summary>進度說明文字</summary>
    [ObservableProperty]
    private string progressText = string.Empty;

    /// <summary>目前作業是否可取消</summary>
    [ObservableProperty]
    private bool canCancelOperation;

    /// <summary>目前頁 (從 1 開始)</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageInfoText))]
    private int currentPage = 1;

    /// <summary>總頁數</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageInfoText))]
    private int pageCount = 1;

    /// <summary>只顯示未通過驗證的列</summary>
    [ObservableProperty]
    private bool showInvalidRowsOnly;

    /// <summary>列數統計文字</summary>
    [ObservableProperty]
    private string rowSummaryText = string.Empty;

    /// <summary>驗證訊息統計文字</summary>
    [ObservableProperty]
    private string issueSummaryText = string.Empty;

    public string PageInfoText => $"{CurrentPage} / {PageCount}";

    public ImportViewModel()
    {
        ResetSingleForm();
        // 剛進入頁面時顯示操作說明，而不是 ResetSingleForm 的「已重設」
        ImportStatusMessage = LocalizationService.T("ImportStart");
        _dbContext = new ExamDbContext();
        _problemRepo = new ProblemRepository(_dbContext);

        // 使用者編輯時會連續觸發，合併成一次彙整驗證訊息
        _issueRefreshTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        _issueRefreshTimer.Tick += (_, _) =>
        {
            _issueRefreshTimer.Stop();
            RefreshValidationSummary();
        };

        _ = LoadLoadedProblemsAsync();
    }

    [ObservableProperty]
    private ObservableCollection<Problem> loadedProblems = new();

    [ObservableProperty]
    private Problem? selectedLoadedProblem;

    [ObservableProperty]
    private int editingProblemId;

    [RelayCommand]
    public void AddSingleTestCase()
    {
        SingleTestCases.Add(new ProblemImportTestCaseModel
        {
            OrderIndex = SingleTestCases.Count + 1,
            IsExample = true
        });
    }

    [RelayCommand]
    public void RemoveSingleTestCase(ProblemImportTestCaseModel? testCase)
    {
        if (testCase == null)
        {
            return;
        }

        SingleTestCases.Remove(testCase);
        ReindexSingleTestCases();
    }

    [RelayCommand]
    public void ResetSingleForm()
    {
        SingleProblemCode = string.Empty;
        SingleExamType = "TQC";
        SingleTitle = string.Empty;
        SingleDescription = string.Empty;
        SingleDifficulty = 1;
        SingleStatus = "Draft";
        SingleSolutionLanguage = "Python";
        SingleSolutionCode = string.Empty;

        SingleTestCases = new ObservableCollection<ProblemImportTestCaseModel>
        {
            new()
            {
                OrderIndex = 1,
                IsExample = true
            }
        };

        ImportStatusMessage = LocalizationService.T("ImportFormReset");
    }

    public Task PreviewSpreadsheetAsync(string filePath) =>
        PreviewSpreadsheetsAsync(string.IsNullOrWhiteSpace(filePath) ? Array.Empty<string>() : new[] { filePath });

    /// <summary>載入並預覽一個或多個檔案 (多個檔案的列會合併，相同題目代碼自動合併成同一題)</summary>
    public async Task PreviewSpreadsheetsAsync(IReadOnlyList<string> filePaths)
    {
        var files = filePaths
            .Where(path => !string.IsNullOrWhiteSpace(path) && File.Exists(path))
            .Where(path => Path.GetExtension(path).ToLowerInvariant() is ".csv" or ".xls" or ".xlsx")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (files.Count == 0)
        {
            ImportStatusMessage = LocalizationService.T("ImportNeedFile");
            return;
        }

        await RunBusyAsync(async () =>
        {
            _selectedFiles = files;
            SpreadsheetFilePath = files.Count == 1 ? files[0] : string.Format(LocalizationService.T("ImportFilesFmt"), files.Count, string.Join("; ", files.Select(Path.GetFileName)));
            await LoadSpreadsheetCoreAsync(files);
        });
    }

    /// <summary>重新解析目前已選取的檔案</summary>
    public Task ReloadSelectedFilesAsync() => PreviewSpreadsheetsAsync(_selectedFiles);

    /// <summary>下載網址上的題庫檔並載入預覽</summary>
    [RelayCommand]
    public async Task LoadFromUrlAsync()
    {
        if (string.IsNullOrWhiteSpace(ImportUrl))
        {
            ImportStatusMessage = LocalizationService.T("ImportNeedUrl");
            return;
        }

        await RunBusyAsync(async () =>
        {
            SetProgress(LocalizationService.T("ImportDownloading"), indeterminate: true);
            _operationCts = new CancellationTokenSource();
            CanCancelOperation = true;
            var token = _operationCts.Token;
            try
            {
                var path = await _importService.DownloadToTempAsync(ImportUrl, token);
                token.ThrowIfCancellationRequested();
                CanCancelOperation = false; // 下載完成，之後的解析無法中途取消
                _selectedFiles = new List<string> { path };
                SpreadsheetFilePath = ImportUrl.Trim();
                await LoadSpreadsheetCoreAsync(_selectedFiles);
            }
            catch (Exception) when (token.IsCancellationRequested)
            {
                ImportStatusMessage = LocalizationService.T("ImportCancelled");
            }
            catch (Exception ex)
            {
                LoggerService.LogError("下載題庫失敗", ex);
                ImportStatusMessage = string.Format(LocalizationService.T("ImportDownloadFailedFmt"), ex.Message);
            }
            finally
            {
                CanCancelOperation = false;
                _operationCts.Dispose();
                _operationCts = null;
            }
        });
    }

    public async Task ImportSpreadsheetAsync()
    {
        if (_allRows.Count == 0 && !_selectedFiles.Any(File.Exists))
        {
            ImportStatusMessage = LocalizationService.T("ImportNeedFile");
            return;
        }

        await RunBusyAsync(async () =>
        {
            _operationCts = new CancellationTokenSource();
            CanCancelOperation = true;
            var token = _operationCts.Token;

            try
            {
                if (_allRows.Count == 0)
                {
                    await LoadSpreadsheetCoreAsync(_selectedFiles);
                }

                // 1. 分塊驗證全部列
                if (!await ValidateAllRowsInChunksAsync(token))
                {
                    ImportStatusMessage = string.Format(LocalizationService.T("ImportValidateCancelledFmt"), RowSummaryText);
                    return;
                }

                var invalidCount = _allRows.Count(row => !row.IsValid);
                if (invalidCount > 0)
                {
                    ShowInvalidRowsOnly = true;
                    ImportStatusMessage = string.Format(LocalizationService.T("ImportInvalidRowsFmt"), invalidCount);
                    return;
                }

                // 2. 合併題目 (背景執行緒)
                SetProgress(LocalizationService.T("ImportPreparing"), indeterminate: true);
                var snapshot = _allRows.ToList();
                var forms = await Task.Run(() => _importService.BuildProblemForms(snapshot), token);

                // 3. 小批次寫入資料庫
                var progress = new Progress<ImportProgressInfo>(info =>
                    SetProgress(string.Format(LocalizationService.T("ImportWritingFmt"), info.Completed, info.Total), info.Percent));
                var result = await _importService.ImportProblemFormsAsync(forms, progress, token, OverwriteExisting);

                ImportStatusMessage = result.Summary;
                await LoadLoadedProblemsAsync();
            }
            catch (OperationCanceledException)
            {
                ImportStatusMessage = LocalizationService.T("ImportCancelled");
            }
            catch (Exception ex)
            {
                LoggerService.LogError("表單匯入失敗", ex);
                ImportStatusMessage = string.Format(LocalizationService.T("ImportFailedFmt"), ex.Message);
            }
            finally
            {
                CanCancelOperation = false;
                _operationCts.Dispose();
                _operationCts = null;
            }
        });
    }

    /// <summary>取消進行中的驗證或匯入</summary>
    [RelayCommand]
    public void CancelOperation()
    {
        _operationCts?.Cancel();
        ProgressText = LocalizationService.T("ImportCancelling");
    }

    public async Task LoadLoadedProblemsAsync()
    {
        // 不載入測試資料，編輯時再個別讀取，避免題庫很大時清單載入卡頓
        await _dbGate.WaitAsync();
        List<Problem> list;
        try
        {
            list = await ExamDbContext.QueryAsync(db => new ProblemRepository(db).GetAllSummaryAsync());
        }
        finally
        {
            _dbGate.Release();
        }

        LoadedProblems = new ObservableCollection<Problem>(list);
    }

    public void LoadProblemForEdit(Problem problem)
    {
        if (problem == null)
        {
            return;
        }

        // fire-and-forget 仍須捕捉例外，否則會變成未觀察例外被靜默吞掉
        _ = LoadProblemForEditCoreAsync(problem);
    }

    private async Task LoadProblemForEditCoreAsync(Problem problem)
    {
        try
        {
            await LoadProblemIntoFormAsync(problem, string.Format(LocalizationService.T("ImportEditingFmt"), problem.ProblemCode));
        }
        catch (Exception ex)
        {
            LoggerService.LogError("載入題目編輯資料失敗", ex);
            ImportStatusMessage = string.Format(LocalizationService.T("ImportEditFailedFmt"), ex.Message);
        }
    }

    [RelayCommand]
    public void AddSpreadsheetRow()
    {
        var row = new ProblemImportSpreadsheetRow
        {
            RowNumber = _allRows.Count + 2,
            ExamType = "TQC",
            Difficulty = 1,
            Status = "Draft",
            SolutionLanguage = "Python",
            OrderIndex = _allRows.Count + 1,
            IsExample = true
        };
        _importService.ValidateRow(row);
        _allRows.Add(row);

        ShowInvalidRowsOnly = false;
        ShowPage(int.MaxValue);
        RefreshValidationSummary();
        ImportStatusMessage = LocalizationService.T("ImportRowAdded");
    }

    [RelayCommand]
    public async Task AddSingleProblem()
    {
        // 只有儲存成功才清空表單，避免驗證失敗時使用者輸入的內容全部消失
        if (await SaveSingleProblemAsync())
        {
            var message = ImportStatusMessage;
            ResetSingleForm();
            ImportStatusMessage = message;
        }
    }

    [RelayCommand]
    public void RemoveSpreadsheetRow(ProblemImportSpreadsheetRow? row)
    {
        if (row == null || !_allRows.Remove(row))
        {
            return;
        }

        _suppressRowValidation = true;
        for (var index = 0; index < _allRows.Count; index++)
        {
            _allRows[index].RowNumber = index + 2;
            _allRows[index].OrderIndex = _allRows[index].OrderIndex <= 0 ? index + 1 : _allRows[index].OrderIndex;
        }
        _suppressRowValidation = false;

        ShowPage(CurrentPage);
        RefreshValidationSummary();
        ImportStatusMessage = LocalizationService.T("ImportRowRemoved");
    }

    [RelayCommand]
    public async Task ValidateSpreadsheetRows()
    {
        if (_allRows.Count == 0)
        {
            ImportStatusMessage = LocalizationService.T("ImportNoRows");
            ValidationIssues = new ObservableCollection<ProblemImportValidationIssue>();
            return;
        }

        await RunBusyAsync(async () =>
        {
            _operationCts = new CancellationTokenSource();
            CanCancelOperation = true;
            try
            {
                var completed = await ValidateAllRowsInChunksAsync(_operationCts.Token);
                ImportStatusMessage = string.Format(LocalizationService.T(completed ? "ImportValidatedFmt" : "ImportValidateCancelledFmt"), RowSummaryText);
            }
            finally
            {
                CanCancelOperation = false;
                _operationCts.Dispose();
                _operationCts = null;
            }
        });
    }

    [RelayCommand]
    public void NextPage() => ShowPage(CurrentPage + 1);

    [RelayCommand]
    public void PreviousPage() => ShowPage(CurrentPage - 1);

    partial void OnShowInvalidRowsOnlyChanged(bool value) => ShowPage(1);

    /// <summary>「匯入 / 更新」- 儲存目前單題表單 (同題號則更新)</summary>
    [RelayCommand]
    public async Task ImportSingleProblemAsync()
    {
        await SaveSingleProblemAsync();
    }

    /// <summary>儲存單題表單，回傳是否成功 (驗證失敗或寫入失敗回傳 false)</summary>
    private async Task<bool> SaveSingleProblemAsync()
    {
        var form = BuildSingleForm();
        var saved = false;

        await RunBusyAsync(async () =>
        {
            try
            {
                var result = await _importService.ImportSingleProblemAsync(form);
                saved = result.ImportedProblems > 0;
                ValidationIssues = new ObservableCollection<ProblemImportValidationIssue>(result.Issues);
                // 驗證失敗時把原因直接寫在狀態列，讓使用者知道要修哪裡
                ImportStatusMessage = saved
                    ? result.Summary
                    : string.Format(LocalizationService.T("ImportSummaryIssuesFmt"), result.Summary,
                        string.Join(LocalizationService.T("ImportIssueSeparator"), result.Issues.Select(issue => issue.Message)));
                if (saved)
                {
                    await LoadLoadedProblemsAsync();
                }
            }
            catch (Exception ex)
            {
                LoggerService.LogError("儲存題目失敗", ex);
                ImportStatusMessage = string.Format(LocalizationService.T("ImportSaveFailedFmt"), ex.InnerException?.Message ?? ex.Message);
            }
        });

        return saved;
    }

    /// <summary>等待使用者確認刪除的題目 (不為 null 時顯示確認對話框)</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDeleteConfirmVisible))]
    private Problem? pendingDeleteProblem;

    public bool IsDeleteConfirmVisible => PendingDeleteProblem != null;

    /// <summary>要求刪除題目 - 先顯示確認對話框</summary>
    [RelayCommand]
    public void DeleteLoadedProblem(Problem? problem)
    {
        PendingDeleteProblem = problem;
    }

    /// <summary>確認刪除 (連同測試資料與作答紀錄，無法復原)</summary>
    [RelayCommand]
    public async Task ConfirmDeleteAsync()
    {
        var problem = PendingDeleteProblem;
        PendingDeleteProblem = null;
        if (problem == null)
        {
            return;
        }

        try
        {
            await _dbGate.WaitAsync();
            try
            {
                await _problemRepo.DeleteAsync(problem.ProblemId);
            }
            finally
            {
                _dbGate.Release();
            }

            await LoadLoadedProblemsAsync();
            ImportStatusMessage = string.Format(LocalizationService.T("ProblemDeletedFmt"), problem.ProblemCode);
        }
        catch (Exception ex)
        {
            LoggerService.LogError("刪除題目失敗", ex);
            ImportStatusMessage = string.Format(LocalizationService.T("DeleteFailedFmt"), ex.InnerException?.Message ?? ex.Message);
        }
    }

    /// <summary>取消刪除</summary>
    [RelayCommand]
    public void CancelDelete()
    {
        PendingDeleteProblem = null;
    }

    [RelayCommand]
    public async Task EditLoadedProblem(Problem? problem)
    {
        if (problem == null)
        {
            return;
        }

        await LoadProblemIntoFormAsync(problem, string.Format(LocalizationService.T("ImportEditingFmt"), problem.ProblemCode));
    }

    public async Task DownloadTemplateAsync(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            ImportStatusMessage = LocalizationService.T("ImportTemplatePath");
            return;
        }

        try
        {
            await File.WriteAllTextAsync(filePath, _importService.BuildTemplateCsv(), Encoding.UTF8);
            ImportStatusMessage = string.Format(LocalizationService.T("ImportTemplateSavedFmt"), filePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 由 async void 的按鈕事件呼叫，例外若不處理會讓程式直接結束 (例如檔案正被 Excel 開啟)
            LoggerService.LogError("儲存匯入模板失敗", ex);
            ImportStatusMessage = string.Format(LocalizationService.T("ImportTemplateFailedFmt"), ex.Message);
        }
    }

    /// <summary>解析檔案 (背景執行緒) 並顯示第一頁</summary>
    private async Task LoadSpreadsheetCoreAsync(IReadOnlyList<string> filePaths)
    {
        SetProgress(LocalizationService.T("ImportParsing"), indeterminate: true);
        try
        {
            var preview = await _importService.PreviewSpreadsheetsAsync(filePaths);

            DetachPageRows();
            _allRows.Clear();
            _allRows.AddRange(preview.Rows);

            ShowInvalidRowsOnly = false;
            ShowPage(1);
            RefreshValidationSummary();
            ImportStatusMessage = string.Format(LocalizationService.T("ImportFileLoadedFmt"), RowSummaryText);
        }
        catch (Exception ex)
        {
            LoggerService.LogError("解析匯入檔案失敗", ex);
            ImportStatusMessage = string.Format(LocalizationService.T("ImportReadFailedFmt"), ex.Message);
        }
    }

    /// <summary>
    /// 分塊驗證全部列：每塊在 UI 執行緒處理後讓出，讓進度條與畫面得以更新
    /// (列物件已綁定到畫面，不能在背景執行緒修改)
    /// </summary>
    /// <returns>是否完整跑完 (取消時回傳 false)</returns>
    private async Task<bool> ValidateAllRowsInChunksAsync(CancellationToken token)
    {
        var total = _allRows.Count;
        _suppressRowValidation = true;
        try
        {
            for (var start = 0; start < total; start += ValidationChunkSize)
            {
                if (token.IsCancellationRequested)
                {
                    return false;
                }

                var end = Math.Min(start + ValidationChunkSize, total);
                for (var index = start; index < end; index++)
                {
                    _importService.NormalizeRow(_allRows[index], index);
                }

                SetProgress(string.Format(LocalizationService.T("ImportValidatingFmt"), end, total), end * 100.0 / total);
                await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            }

            return true;
        }
        finally
        {
            _suppressRowValidation = false;
            if (ShowInvalidRowsOnly)
            {
                ShowPage(1);
            }
            RefreshValidationSummary();
        }
    }

    /// <summary>切換顯示頁，只有目前頁的列會綁定到畫面並監聽編輯</summary>
    private void ShowPage(int page)
    {
        var source = ShowInvalidRowsOnly ? _allRows.Where(row => !row.IsValid).ToList() : _allRows;

        PageCount = Math.Max(1, (int)Math.Ceiling(source.Count / (double)PreviewPageSize));
        CurrentPage = Math.Clamp(page, 1, PageCount);

        DetachPageRows();
        var pageRows = source.Skip((CurrentPage - 1) * PreviewPageSize).Take(PreviewPageSize).ToList();
        foreach (var row in pageRows)
        {
            row.PropertyChanged += OnPreviewRowPropertyChanged;
        }

        PreviewRows = new ObservableCollection<ProblemImportSpreadsheetRow>(pageRows);
    }

    private void DetachPageRows()
    {
        foreach (var row in PreviewRows)
        {
            row.PropertyChanged -= OnPreviewRowPropertyChanged;
        }
    }

    /// <summary>動態驗證：使用者編輯某列欄位時立即重新驗證該列</summary>
    private void OnPreviewRowPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_suppressRowValidation || sender is not ProblemImportSpreadsheetRow row || !ProblemImportSpreadsheetRow.IsDataProperty(e.PropertyName))
        {
            return;
        }

        _importService.ValidateRow(row);
        _issueRefreshTimer.Stop();
        _issueRefreshTimer.Start();
    }

    /// <summary>重新統計列數與驗證訊息 (僅顯示前 MaxDisplayedIssues 筆)</summary>
    private void RefreshValidationSummary()
    {
        var total = _allRows.Count;
        var invalid = _allRows.Count(row => !row.IsValid);
        var problemCount = _allRows.Select(row => row.ProblemCode.Trim().ToUpperInvariant()).Distinct().Count();
        RowSummaryText = total == 0
            ? string.Empty
            : string.Format(LocalizationService.T("ImportRowSummaryFmt"), total, problemCount, total - invalid, invalid);

        var issues = _importService.BuildIssues(_allRows);
        ValidationIssues = new ObservableCollection<ProblemImportValidationIssue>(issues.Take(MaxDisplayedIssues));
        IssueSummaryText = issues.Count > MaxDisplayedIssues
            ? string.Format(LocalizationService.T("ImportIssuesLimitedFmt"), issues.Count, MaxDisplayedIssues)
            : issues.Count == 0 ? string.Empty : string.Format(LocalizationService.T("ImportIssuesFmt"), issues.Count);
    }

    private void SetProgress(string text, double percent = 0, bool indeterminate = false)
    {
        IsProgressVisible = true;
        IsProgressIndeterminate = indeterminate;
        ProgressValue = percent;
        ProgressText = text;
    }

    private async Task LoadProblemIntoFormAsync(Problem problem, string statusMessage)
    {
        EditingProblemId = problem.ProblemId;
        SingleProblemCode = problem.ProblemCode;
        SingleExamType = problem.ExamType;
        SingleTitle = problem.Title;
        SingleDescription = problem.Description;
        SingleDifficulty = problem.Difficulty;
        SingleStatus = problem.Status;
        SingleSolutionLanguage = problem.SolutionLanguage;
        SingleSolutionCode = problem.SolutionCode;

        List<TestCase> testCases;
        if (problem.TestCases.Count > 0)
        {
            testCases = problem.TestCases.OrderBy(testCase => testCase.OrderIndex).ToList();
        }
        else
        {
            await _dbGate.WaitAsync();
            try
            {
                testCases = await _problemRepo.GetTestCasesAsync(problem.ProblemId);
            }
            finally
            {
                _dbGate.Release();
            }
        }

        SingleTestCases = new ObservableCollection<ProblemImportTestCaseModel>(
            testCases.Select(testCase => new ProblemImportTestCaseModel
            {
                OrderIndex = testCase.OrderIndex,
                Input = testCase.Input,
                ExpectedOutput = testCase.ExpectedOutput,
                IsExample = testCase.IsExample
            }));

        ImportStatusMessage = statusMessage;
    }

    /// <summary>測資套用與表單匯入相同的規則：開頭空白行、縮排可能就是測資本身，不可直接 Trim</summary>
    private ProblemImportTestCaseModel NormalizeTestData(ProblemImportTestCaseModel testCase)
    {
        var row = new ProblemImportSpreadsheetRow { TestInput = testCase.Input, ExpectedOutput = testCase.ExpectedOutput };
        _importService.NormalizeRow(row, 0);
        return new ProblemImportTestCaseModel
        {
            OrderIndex = testCase.OrderIndex,
            Input = row.TestInput,
            ExpectedOutput = row.ExpectedOutput,
            IsExample = testCase.IsExample
        };
    }

    private ProblemImportFormModel BuildSingleForm()
    {
        return new ProblemImportFormModel
        {
            ProblemCode = SingleProblemCode.Trim(),
            ExamType = string.IsNullOrWhiteSpace(SingleExamType) ? "TQC" : SingleExamType.Trim(),
            Title = SingleTitle.Trim(),
            Description = SingleDescription.Trim(),
            Difficulty = SingleDifficulty,
            Status = string.IsNullOrWhiteSpace(SingleStatus) ? "Draft" : SingleStatus.Trim(),
            SolutionLanguage = string.IsNullOrWhiteSpace(SingleSolutionLanguage) ? "Python" : SingleSolutionLanguage.Trim(),
            SolutionCode = SingleSolutionCode,
            TestCases = SingleTestCases
                .Select(NormalizeTestData)
                .Select((testCase, index) => new ProblemImportTestCaseModel
                {
                    OrderIndex = testCase.OrderIndex <= 0 ? index + 1 : testCase.OrderIndex,
                    Input = testCase.Input,
                    ExpectedOutput = testCase.ExpectedOutput,
                    IsExample = testCase.IsExample
                })
                .ToList()
        };
    }

    private void ReindexSingleTestCases()
    {
        for (var index = 0; index < SingleTestCases.Count; index++)
        {
            SingleTestCases[index].OrderIndex = index + 1;
        }
    }

    private async Task RunBusyAsync(Func<Task> action)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        try
        {
            await action();
        }
        finally
        {
            IsBusy = false;
            IsProgressVisible = false;
            IsProgressIndeterminate = false;
            ProgressValue = 0;
        }
    }

    /// <summary>釋放資源（DbContext、計時器、取消權杖、匯入Service）</summary>
    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;

        _issueRefreshTimer.Stop();
        _operationCts?.Cancel();
        _operationCts?.Dispose();
        _dbGate.Dispose();
        _dbContext.Dispose();
        _importService.Dispose();
        GC.SuppressFinalize(this);
    }
}
