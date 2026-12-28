using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Avalonia.Threading;
using B3.Data;
using B3.Services;
using B3.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace B3.ViewModels;

/// <summary>
/// 開始畫面ViewModel - 提供熱門考照卡片與進度- 考試種類整理
/// </summary>
public partial class HomeViewModel : ViewModelBase
{
    /// <summary>父視窗 ViewModel</summary>
    private MainWindowViewModel? _mainVM;

    /// <summary>所有考照卡片 - 不再區分熱門/其他，統一顯示</summary>
    [ObservableProperty]
    private ObservableCollection<ExamCard> allCards = new();

    /// <summary>快速開始卡片中目前選取的考照類型</summary>
    [ObservableProperty]
    private ExamCard? selectedCard;

    /// <summary>目前是否完全沒有任何題庫 (用於顯示空狀態畫面)</summary>
    [ObservableProperty]
    private bool hasNoBanks;

    /// <summary>已載入且有題庫 (顯示卡片、統計與下拉選單)</summary>
    [ObservableProperty]
    private bool hasBanks;

    /// <summary>載入失敗的原因；不為空時顯示錯誤與重試，不可誤報成「尚無題庫」</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLoadFailed))]
    private string loadError = string.Empty;

    public bool IsLoadFailed => LoadError.Length > 0;

    /// <summary>可用的題庫數量 (首頁主視覺的統計)</summary>
    [ObservableProperty]
    private int bankCount;

    /// <summary>所有題庫可出題的題目總數</summary>
    [ObservableProperty]
    private int totalQuestionCount;

    /// <summary>依時段問候 (早安 / 午安 / 晚安)</summary>
    public string Greeting => B3.Localization.LocalizationService.T(DateTime.Now.Hour switch
    {
        < 5 => "GreetingNight",
        < 12 => "GreetingMorning",
        < 18 => "GreetingAfternoon",
        _ => "GreetingEvening"
    });

    private bool _cardsLoaded;

    /// <summary>
    /// 延遲載入考照列表 - 由 HomeView 的 Loaded 事件觸發，
    /// 而非在建構函式中立即查詢，避免程式一啟動(尚未顯示畫面前)就預先載入資料庫。
    /// </summary>
    public Task EnsureCardsLoadedAsync()
    {
        if (_cardsLoaded)
        {
            return Task.CompletedTask;
        }

        _cardsLoaded = true;
        return LoadCardsAsync();
    }

    /// <summary>
    /// 從 catalog.db 讀取考試種類，並查詢 exam.db 取得各題庫的實際題數後組成卡片。
    /// 題庫卡片完全由資料庫動態組成，不再寫死任何預設題庫；
    /// 一旦沒有任何題庫，HasNoBanks 會變 true 以顯示空狀態畫面。
    /// </summary>
    [RelayCommand]
    private async Task LoadCardsAsync()
    {
        var all = new ObservableCollection<ExamCard>();
        var error = string.Empty;

        try
        {
            // 在背景查詢，見 ExamDbContext.QueryAsync
            all = await Task.Run(QueryCardsAsync);
        }
        catch (Exception ex)
        {
            LoggerService.LogError("從資料庫載入題庫卡片失敗", ex);
            error = ex.GetBaseException().Message;
        }

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            AllCards = all;
            LoadError = error;
            HasBanks = all.Count > 0;
            HasNoBanks = all.Count == 0 && error.Length == 0;
            BankCount = all.Count;
            TotalQuestionCount = all.Sum(card => card.QuestionCount);
            SelectedCard = all.FirstOrDefault();
        });
    }

    /// <summary>查詢考試種類、題數與進度並組成卡片</summary>
    private static async Task<ObservableCollection<ExamCard>> QueryCardsAsync()
    {
        var all = new ObservableCollection<ExamCard>();

        // 先查各題庫的實際題數與完成進度
        Dictionary<string, int> questionCounts;
        Dictionary<string, int> progress;
        using (var examContext = new ExamDbContext())
        {
            var problemRepo = new ProblemRepository(examContext);
            questionCounts = await problemRepo.GetActiveCountByExamTypeAsync();
            progress = await problemRepo.GetProgressByExamTypeAsync();
        }

        List<ExamCategory> categories;
        using (var catalogContext = new ExamCatalogDbContext())
        {
            var categoryRepo = new ExamCategoryRepository(catalogContext);

            // 題庫已有題目但目錄缺少對應種類時 (例如啟動時自動匯入的內建題庫)，自動補上卡片，
            // 避免「已載入題庫」頁有題目、首頁卻顯示尚無題庫
            foreach (var examType in questionCounts.Keys)
            {
                await categoryRepo.EnsureExistsAsync(examType);
            }

            categories = await categoryRepo.GetAllOrderedAsync();
        }

        if (categories.Count > 0)
        {
            foreach (var category in categories)
            {
                var questionCount = questionCounts.TryGetValue(category.ExamType, out var count) ? count : 0;
                var card = new ExamCard(category.Title, category.ExamType, category.Tag,
                    ExamCategoryRepository.DisplayDescription(category), questionCount, category.DurationMinutes,
                    progress.GetValueOrDefault(category.ExamType));

                all.Add(card);
            }
        }

        return all;
    }

    /// <summary>設定父視窗 ViewModel - 用於導航</summary>
    public void SetMainViewModel(MainWindowViewModel mainVM)
    {
        _mainVM = mainVM;
    }

    /// <summary>前往匯入題庫頁面 - 由「匯入題庫」按鈕或空狀態畫面呼叫</summary>
    [RelayCommand]
    public void GoToImport()
    {
        _mainVM?.ShowImport();
    }

    /// <summary>啟動考試 - 由卡片按鈕或快速開始卡片的下拉選單呼叫</summary>
    [RelayCommand(CanExecute = nameof(CanStartExam))]
    public async System.Threading.Tasks.Task StartExamAsync(ExamCard card)
    {
        if (card == null)
        {
            LoggerService.LogWarning("未收到考試卡片參數，無法啟動考試");
            return;
        }

        if (_mainVM == null)
        {
            LoggerService.LogWarning("MainWindowViewModel 未設定");
            return;
        }

        try
        {
            LoggerService.LogDebug($"從卡片啟動考試: {card.Title}");
            await _mainVM.StartExamFromCardAsync(card);
        }
        catch (Exception ex)
        {
            LoggerService.LogError("啟動考試失敗", ex);
        }
    }

    /// <summary>「開始練習」按鈕的可執行狀態 - 需選取到一個考照類型且父 ViewModel 已設定</summary>
    private bool CanStartExam(ExamCard card) => card != null && _mainVM != null;

    partial void OnSelectedCardChanged(ExamCard? value)
    {
        StartExamCommand.NotifyCanExecuteChanged();
    }
}

/// <summary>
/// 考照卡片資料 - 代表一個考試類型
/// </summary>
public class ExamCard
{
    public ExamCard(string title, string examType, string tag, string description, int questionCount, int durationMinutes, int progressPercent)
    {
        Title = title;
        ExamType = examType;
        Tag = tag;
        Description = description;
        QuestionCount = questionCount;
        DurationMinutes = durationMinutes;
        ProgressPercent = progressPercent;
    }

    /// <summary>顯示的標題</summary>
    public string Title { get; }
    
    /// <summary>考試類型 (TQC, CPE, APCS 等)</summary>
    public string ExamType { get; }
    
    /// <summary>標籤 (熱門, 新增等)</summary>
    public string Tag { get; }
    
    /// <summary>描述文字</summary>
    public string Description { get; }
    
    /// <summary>題目總數</summary>
    public int QuestionCount { get; }
    
    /// <summary>建議時間(分鐘)</summary>
    public int DurationMinutes { get; }
    
    /// <summary>進度百分比</summary>
    public int ProgressPercent { get; }
}