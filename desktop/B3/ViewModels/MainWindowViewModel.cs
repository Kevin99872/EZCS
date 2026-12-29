﻿using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using B3.Localization;
using B3.Services;
using B3.Models;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;

namespace B3.ViewModels;

/// <summary>
/// 主窗口ViewModel - 協調各頁面的切換和全局狀態
/// 職責: 管理當前顯示的視圖 切換不同功能頁面
/// </summary>
public partial class MainWindowViewModel : ViewModelBase, IDisposable
{
    /// <summary>側欄顯示的版本號，例如 v2.1.0</summary>
    public string VersionText => AppInfo.VersionText;

    /// <summary>側欄收合寬度；展開寬度可由使用者拖拉調整</summary>
    private const double CollapsedWidth = 64;

    /// <summary>側欄與視窗邊緣、內容之間的間距</summary>
    private const double SidebarGap = 12;

    /// <summary>當前顯示的視圖</summary>
    [ObservableProperty]
    private object currentView = new object();

    /// <summary>頁面過渡效果 - 全站共用線性淡入 (減少動畫時為直接切換)，見 ThemeService.PageTransition</summary>
    [ObservableProperty]
    private IPageTransition? pageTransition = ThemeService.PageTransition;

    /// <summary>主選單清單</summary>
    [ObservableProperty]
    private ObservableCollection<NavItem> mainItems = new();

    /// <summary>工具清單</summary>
    [ObservableProperty]
    private ObservableCollection<NavItem> toolItems = new();

    /// <summary>主選單選取</summary>
    [ObservableProperty]
    private NavItem? selectedMainItem;

    /// <summary>工具選取</summary>
    [ObservableProperty]
    private NavItem? selectedToolItem;

    /// <summary>側欄是否收合</summary>
    [ObservableProperty]
    private bool isSidebarCollapsed = false;

    /// <summary>側欄是否展開</summary>
    [ObservableProperty]
    private bool isSidebarExpanded = true;

    /// <summary>側欄寬度 (含滑鼠移入時的暫時展開)</summary>
    [ObservableProperty]
    private double sidebarWidth = SidebarLayout.DefaultWidth;

    /// <summary>
    /// 內容區左側保留給側欄的寬度 - 只隨「收合 / 展開」切換改變，滑鼠移入暫時展開時不變，
    /// 讓側欄浮在內容上方，避免動畫的每一幀都讓整頁 (含程式編輯器) 重新排版
    /// </summary>
    [ObservableProperty]
    private double sidebarReserveWidth = SidebarLayout.DefaultWidth + SidebarGap * 2;

    /// <summary>側欄是否放在視窗右側</summary>
    [ObservableProperty]
    private bool isSidebarRight;

    /// <summary>側欄是否以浮層方式覆蓋在內容上 (收合狀態下滑鼠移入)</summary>
    [ObservableProperty]
    private bool isSidebarOverlay;

    /// <summary>滑鼠是否停留側欄</summary>
    [ObservableProperty]
    private bool isSidebarHovering = false;

    /// <summary>是否可切換頁面</summary>
    [ObservableProperty]
    private bool canNavigate = true;

    private bool _isNarrowWindow;
    private double _expandedWidth = SidebarLayout.DefaultWidth;

    /// <summary>使用者自己選擇的收合狀態；視窗變窄時的自動收合不算，變寬後要回到這個狀態</summary>
    private bool _prefersCollapsed;
    private ExamViewModel? _trackedExamViewModel;
    private ExamResultViewModel? _trackedExamResultViewModel;
    private IDisposable? _previousViewDisposable;
    private bool _isDisposed;

    public MainWindowViewModel()
    {
        LoggerService.LogDebug("MainWindowViewModel 初始化...");
        try
        {
            RestoreSidebar(LayoutStore.Current.Sidebar);
            InitializeNavigation();
            LocalizationService.Instance.LanguageChanged += OnLanguageChanged;
            NavigateTo("home");
            SelectedMainItem = MainItems.FirstOrDefault(item => item.Key == "home");
            LoggerService.LogDebug("MainWindowViewModel 初始化完成");
        }
        catch (Exception ex)
        {
            LoggerService.LogError("MainWindowViewModel 初始化失敗", ex);
        }
    }

    /// <summary>釋放資源（追蹤的 ViewModel 等）</summary>
    public void Dispose()
    {
        if (_isDisposed) return;
        _isDisposed = true;

        LocalizationService.Instance.LanguageChanged -= OnLanguageChanged;

        // 釋放追蹤的 ExamViewModel 和 ExamResultViewModel
        _trackedExamViewModel?.Dispose();
        _trackedExamViewModel = null;
        _trackedExamResultViewModel?.Dispose();
        _trackedExamResultViewModel = null;

        // 釋放舊的 CurrentView
        _previousViewDisposable?.Dispose();
        _previousViewDisposable = null;

        GC.SuppressFinalize(this);
    }

    /// <summary>切換側欄狀態</summary>
    [RelayCommand]
    public void ToggleSidebar()
    {
        IsSidebarCollapsed = !IsSidebarCollapsed;
        if (!_isNarrowWindow)
        {
            _prefersCollapsed = IsSidebarCollapsed;
            SaveSidebar();
        }
    }

    /// <summary>把側欄放到視窗的左側或右側</summary>
    public void MoveSidebar(bool toRight)
    {
        IsSidebarRight = toRight;
        SaveSidebar();
    }

    /// <summary>調整側欄展開寬度 (超出範圍時停在上下限)；拖拉過程不存檔，放開時再呼叫 SaveSidebar</summary>
    public void ResizeSidebar(double width)
    {
        _expandedWidth = Math.Clamp(width, SidebarLayout.MinWidth, SidebarLayout.MaxWidth);
        UpdateSidebarState();
    }

    public void SaveSidebar() => LayoutStore.Current.Sidebar = new SidebarLayout(IsSidebarRight, _expandedWidth, _prefersCollapsed);

    /// <summary>側欄還原成預設的位置、寬度與展開狀態</summary>
    public void ResetSidebar()
    {
        RestoreSidebar(new SidebarLayout());
        SaveSidebar();
    }

    private void RestoreSidebar(SidebarLayout layout)
    {
        IsSidebarRight = layout.IsRight;
        _expandedWidth = layout.Width;
        _prefersCollapsed = layout.IsCollapsed;
        IsSidebarCollapsed = _isNarrowWindow || layout.IsCollapsed;
        UpdateSidebarState();
    }

    /// <summary>視窗寬度改變時調整側欄</summary>
    public void UpdateResponsiveState(double width)
    {
        // 只在跨越寬度門檻時自動收合 / 展開，避免每次調整視窗大小都覆蓋使用者手動切換的狀態
        var isNarrow = width < 980;
        if (isNarrow == _isNarrowWindow)
        {
            return;
        }

        _isNarrowWindow = isNarrow;
        IsSidebarCollapsed = isNarrow || _prefersCollapsed;
    }

    /// <summary>初始化導航項目</summary>
    private void InitializeNavigation()
    {
        MainItems = new ObservableCollection<NavItem>
        {
            new("home", LocalizationService.T("NavHome")),
            new("question", LocalizationService.T("NavQuestion")),
            new("bank", LocalizationService.T("NavBank")),
            new("import", LocalizationService.T("NavImport"))
        };

        ToolItems = new ObservableCollection<NavItem>
        {

            new("localai", LocalizationService.T("NavLocalAi")),
            new("style", LocalizationService.T("NavStyle"))
        };
    }

    /// <summary>導航項目的字串表鍵值</summary>
    private static string NavTitleKey(string key) => key switch
    {
        "home" => "NavHome",
        "question" => "NavQuestion",
        "bank" => "NavBank",
        "import" => "NavImport",
        "style" => "NavStyle",
        "localai" => "NavLocalAi",
        _ => key
    };

    /// <summary>語言切換時就地更新導航文字 - 不重建集合以保留選取狀態</summary>
    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        foreach (var item in MainItems)
        {
            item.Title = LocalizationService.T(NavTitleKey(item.Key));
        }

        foreach (var item in ToolItems)
        {
            item.Title = LocalizationService.T(NavTitleKey(item.Key));
        }
    }

    /// <summary>主選單變更時導向對應頁面</summary>
    partial void OnSelectedMainItemChanged(NavItem? value)
    {
        if (value == null)
        {
            return;
        }

        if (!CanNavigate)
        {
            SelectedMainItem = null;
            return;
        }

        SelectedToolItem = null;
        NavigateTo(value.Key);
    }

    /// <summary>工具選單變更時導向對應頁面</summary>
    partial void OnSelectedToolItemChanged(NavItem? value)
    {
        if (value == null)
        {
            return;
        }

        if (!CanNavigate)
        {
            SelectedToolItem = null;
            return;
        }

        SelectedMainItem = null;
        NavigateTo(value.Key);
    }

    /// <summary>目前頁面變更時同步導航鎖定狀態</summary>
    partial void OnCurrentViewChanged(object value)
    {
        // 切換頁面時，釋放舊的 ViewModel 資源
        _previousViewDisposable?.Dispose();
        if (CurrentView is IDisposable disposable)
        {
            _previousViewDisposable = disposable;
        }

        TrackExamViewModel(CurrentView as ExamViewModel);
        TrackExamResultViewModel(CurrentView as ExamResultViewModel);

        if (CurrentView is ExamResultViewModel resultVM)
        {
            resultVM.RequestHomeNavigation = () => NavigateToPage("home");
        }

        UpdateNavigationState();
    }

    /// <summary>更新側欄顯示</summary>
    partial void OnIsSidebarCollapsedChanged(bool value)
    {
        UpdateSidebarState();
    }

    /// <summary>更新側欄滑鼠狀態</summary>
    partial void OnIsSidebarHoveringChanged(bool value)
    {
        UpdateSidebarState();
    }

    /// <summary>更新側欄狀態</summary>
    private void UpdateSidebarState()
    {
        IsSidebarExpanded = !IsSidebarCollapsed || IsSidebarHovering;
        SidebarWidth = IsSidebarExpanded ? _expandedWidth : CollapsedWidth;
        SidebarReserveWidth = (IsSidebarCollapsed ? CollapsedWidth : _expandedWidth) + SidebarGap * 2;
        IsSidebarOverlay = IsSidebarCollapsed && IsSidebarHovering;
    }

    /// <summary>設定側欄滑鼠狀態</summary>
    public void SetSidebarHover(bool isHovering)
    {
        IsSidebarHovering = isHovering;
    }

    /// <summary>切換顯示視圖</summary>
    private void NavigateTo(string key)
    {
        if (!CanNavigate)
        {
            return;
        }


        object newView;
        try
        {
            newView = key switch
            {
                "home" => new HomeViewModel(),
                // 將 question 導向題目列表 ViewModel
                "question" => new ProblemListViewModel(),
                "bank" => new BankViewModel(),
                "import" => new ImportViewModel(),
                
            "style" => new StyleViewModel(),
                "localai" => new LocalLlmViewModel(),
                "settings" => new SettingsViewModel(),
            _ => new HomeViewModel()
        };
        }
        catch (Exception ex)
        {
            // 單一頁面的 ViewModel 建構失敗時保留目前頁面，不讓例外直接終止程式
            LoggerService.LogError($"建立頁面失敗: {key}", ex);
            return;
        }

        // 如果是需要父引用的 ViewModel，設定其父 ViewModel 引用以支援導航
        if (newView is SettingsViewModel settingsVM)
        {
            settingsVM.RequestNavigate = NavigateToPage;
        }

        if (newView is HomeViewModel homeVM)
        {
            homeVM.SetMainViewModel(this);
        }

        if (newView is ProblemListViewModel problemListVM)
        {
            problemListVM.SetMainViewModel(this);
        }

        if (newView is BankViewModel bankVM)
        {
            bankVM.SetMainViewModel(this);
        }

        CurrentView = newView;
    }

    /// <summary>依導航鍵值切換頁面 (同步更新側欄選取)，供其他頁面的連結按鈕使用</summary>
    public void NavigateToPage(string key)
    {
        if (!CanNavigate)
        {
            return;
        }

        var main = MainItems.FirstOrDefault(item => item.Key == key);
        if (main != null)
        {
            SelectedMainItem = main;
            return;
        }

        var tool = ToolItems.FirstOrDefault(item => item.Key == key);
        if (tool != null)
        {
            SelectedToolItem = tool;
        }
    }

    /// <summary>從考試卡片啟動考試 - 由 HomeView 呼叫</summary>
    public async System.Threading.Tasks.Task StartExamFromCardAsync(ExamCard card)
    {
        var examVM = new ExamViewModel();
        examVM.RequestHomeNavigation = () => NavigateToPage("home");
        examVM.RequestResultNavigation = resultViewModel =>
        {
            if (resultViewModel != null)
            {
                resultViewModel.RequestHomeNavigation = () => NavigateToPage("home");
                CurrentView = resultViewModel;
                SelectedMainItem = null;
                SelectedToolItem = null;
            }
        };
        CurrentView = examVM;
        SelectedMainItem = null;
        SelectedToolItem = null;

        try
        {
            await examVM.StartExamFromCardAsync(card);
        }
        catch (Exception ex)
        {
            LoggerService.LogError("載入考試資訊失敗", ex);
            examVM.OutputResult = string.Format(LocalizationService.T("ExamInfoFailedFmt"), ex.Message);
        }
    }

    /// <summary>顯示題目瀏覽列表</summary>
    [RelayCommand]
    public void ShowProblemList()
    {
        var vm = new ProblemListViewModel();
        vm.SetMainViewModel(this);
        CurrentView = vm;
        LoggerService.LogDebug("切換至題目列表視圖");
    }

    /// <summary>顯示匯入頁面</summary>
    public void ShowImport(Problem? problem = null)
    {
        // 先同步導覽選取（NavigateTo 會建立預設匯入視圖），
        // 再以目標 VM 覆蓋 CurrentView；若順序相反，SelectedMainItem 的
        // 變更處理會用新的 ImportViewModel 覆蓋已含編輯狀態的 VM
        SelectedMainItem = MainItems.FirstOrDefault(item => item.Key == "import");
        SelectedToolItem = null;

        var vm = new ImportViewModel();
        if (problem != null)
        {
            vm.LoadProblemForEdit(problem);
        }

        CurrentView = vm;
        LoggerService.LogDebug("切換至匯入視圖");
    }

    /// <summary>顯示考試介面</summary>
    [RelayCommand]
    public void ShowExam()
    {
        CurrentView = new ExamViewModel();
        LoggerService.LogDebug("切換至考試視圖");
    }

    private void TrackExamResultViewModel(ExamResultViewModel? viewModel)
    {
        if (_trackedExamResultViewModel != null)
        {
            _trackedExamResultViewModel.PropertyChanged -= OnTrackedExamResultViewModelPropertyChanged;
        }

        _trackedExamResultViewModel = viewModel;

        if (_trackedExamResultViewModel != null)
        {
            _trackedExamResultViewModel.PropertyChanged += OnTrackedExamResultViewModelPropertyChanged;
        }
    }

    private void OnTrackedExamResultViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
    }

    /// <summary>顯示系統設定</summary>
    [RelayCommand]
    public void ShowSettings()
    {
        NavigateTo("settings");
        LoggerService.LogDebug("切換至設定視圖");
    }

    /// <summary>側欄設定按鈕</summary>
    [RelayCommand]
    public void OpenSettings()
    {
        if (!CanNavigate)
        {
            return;
        }

        SelectedMainItem = null;
        SelectedToolItem = null;
        NavigateTo("settings");
    }

    /// <summary>追蹤考試頁面狀態變化</summary>
    private void TrackExamViewModel(ExamViewModel? examVM)
    {
        if (_trackedExamViewModel != null)
        {
            _trackedExamViewModel.PropertyChanged -= OnTrackedExamViewModelPropertyChanged;
        }

        _trackedExamViewModel = examVM;

        if (_trackedExamViewModel != null)
        {
            _trackedExamViewModel.PropertyChanged += OnTrackedExamViewModelPropertyChanged;
        }
    }

    /// <summary>考試狀態改變時更新導航鎖定</summary>
    private void OnTrackedExamViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ExamViewModel.IsExamActive) ||
            e.PropertyName == nameof(ExamViewModel.IsPreparingExam))
        {
            UpdateNavigationState();
        }
    }

    /// <summary>更新是否可導航</summary>
    private void UpdateNavigationState()
    {
        if (CurrentView is ExamViewModel examVM)
        {
            CanNavigate = !examVM.IsExamActive && !examVM.IsPreparingExam;
            return;
        }

        CanNavigate = true;
    }
}

/// <summary>
/// 導航項目 - Title 可於語言切換時就地更新
/// </summary>
public partial class NavItem : ObservableObject
{
    public NavItem(string key, string title)
    {
        Key = key;
        Title = title;
    }

    public string Key { get; }

    /// <summary>導航圖示 (16x16 向量路徑) - 新增頁面時在 IconData 補上對應鍵值</summary>
    public Avalonia.Media.Geometry Icon => Avalonia.Media.Geometry.Parse(IconData(Key));

    private static string IconData(string key) => key switch
    {
        "home" => "M8 1.5 1 8h2v6.5h4V10h2v4.5h4V8h2z",
        "question" => "M2 3h12v2H2zM2 7h12v2H2zM2 11h8v2H2z",
        "bank" => "M8 1 1 4.5 8 8l7-3.5zM1 8l7 3.5L15 8v2.2l-7 3.5-7-3.5z",
        "import" => "M7 1h2v7h3l-4 4-4-4h3zM2 13h12v2H2z",
        "localai" => "M4 4h8v8H4zM6 6v4h4V6zM6 1h1v3H6zM9 1h1v3H9zM6 12h1v3H6zM9 12h1v3H9zM1 6h3v1H1zM1 9h3v1H1zM12 6h3v1h-3zM12 9h3v1h-3z",
        "style" => "M1 4h8v1.5H1zM12 4h3v1.5h-3zM9.5 2.5h2v4.5h-2zM1 10.5h3v1.5H1zM7 10.5h8v1.5H7zM4.5 9h2v4.5h-2z",
        _ => "M3 3h10v10H3z"
    };

    [ObservableProperty]
    private string title = string.Empty;

    [ObservableProperty]
    private string shortTitle = string.Empty;

    partial void OnTitleChanged(string value)
    {
        ShortTitle = string.IsNullOrWhiteSpace(value) ? string.Empty : value.Substring(0, 1);
    }
}