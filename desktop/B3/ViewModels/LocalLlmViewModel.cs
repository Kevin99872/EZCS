using B3.Localization;
using B3.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace B3.ViewModels;

/// <summary>Ollama 目前狀態</summary>
public enum OllamaState
{
    Checking,
    NotInstalled,
    Stopped,
    Running
}

/// <summary>已安裝的模型</summary>
public sealed partial class InstalledModelItem : ObservableObject
{
    public InstalledModelItem(OllamaModelInfo info)
    {
        Name = info.Name;
        SizeText = LocalLlmViewModel.FormatSize(info.Size);
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(info.ParameterSize)) parts.Add(info.ParameterSize);
        if (!string.IsNullOrWhiteSpace(info.Quantization)) parts.Add(info.Quantization);
        parts.Add(SizeText);
        if (info.Modified > DateTime.MinValue) parts.Add(info.Modified.ToLocalTime().ToString("yyyy-MM-dd"));
        DetailText = string.Join(" · ", parts);
    }

    public string Name { get; }
    public string SizeText { get; }
    public string DetailText { get; }

    /// <summary>是否為 AI 助教目前使用的模型</summary>
    [ObservableProperty]
    private bool isActive;
}

/// <summary>推薦模型 (直接使用 Ollama 模型庫名稱)</summary>
public sealed partial class CatalogModelItem : ObservableObject
{
    public CatalogModelItem(string title, string pullName, string size, string description)
    {
        Title = title;
        PullName = pullName;
        SizeText = size;
        Description = description;
    }

    public string Title { get; }
    public string PullName { get; }
    public string SizeText { get; }
    public string Description { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanInstall))]
    private bool isInstalled;

    public bool CanInstall => !IsInstalled;
}

/// <summary>Hugging Face 搜尋結果</summary>
public sealed class HfModelItem
{
    public HfModelItem(HfModel model)
    {
        Model = model;
        DownloadsText = "↓ " + LocalLlmViewModel.FormatCount(model.Downloads);
        LikesText = "♥ " + LocalLlmViewModel.FormatCount(model.Likes);
    }

    public HfModel Model { get; }
    public string Id => Model.Id;
    public string Name => Model.Name;
    public string Author => Model.Author;
    public string DownloadsText { get; }
    public string LikesText { get; }
}

/// <summary>某個模型的一種量化版本</summary>
public sealed partial class QuantItem : ObservableObject
{
    public QuantItem(string repoId, HfQuant quant, bool recommended)
    {
        Label = quant.Label;
        SizeText = LocalLlmViewModel.FormatSize(quant.SizeBytes);
        PullName = $"hf.co/{repoId}:{quant.Label}";
        IsRecommended = recommended;
    }

    public string Label { get; }
    public string SizeText { get; }
    public string PullName { get; }
    public bool IsRecommended { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanInstall))]
    private bool isInstalled;

    public bool CanInstall => !IsInstalled;
}

/// <summary>
/// 本機 AI ViewModel - 偵測 / 安裝 / 啟動 Ollama，從推薦清單或 Hugging Face 挑模型並自動下載，管理已安裝模型
/// 連結: LocalLlmView / OllamaManager / HuggingFaceService / LocalSettingsService (選用模型)
/// </summary>
public sealed partial class LocalLlmViewModel : ViewModelBase
{
    private readonly LocalSettingsService _settingsService = new();
    private CancellationTokenSource? _pullCts;
    private CancellationTokenSource? _quantCts;
    private List<OllamaModelInfo> _installed = new();

    public LocalLlmViewModel()
    {
        Catalog = new List<CatalogModelItem>
        {
            new("Qwen2.5 Coder 1.5B", "qwen2.5-coder:1.5b", "≈ 1.0 GB", LocalizationService.T("CatQwenSmall")),
            new("Qwen2.5 Coder 3B", "qwen2.5-coder:3b", "≈ 1.9 GB", LocalizationService.T("CatQwenMid")),
            new("Qwen2.5 Coder 7B", "qwen2.5-coder:7b", "≈ 4.7 GB", LocalizationService.T("CatQwenLarge")),
            new("Llama 3.2 3B", "llama3.2:3b", "≈ 2.0 GB", LocalizationService.T("CatLlama3")),
            new("Gemma 2 2B", "gemma2:2b", "≈ 1.6 GB", LocalizationService.T("CatGemma")),
            new("Phi-3 Mini", "phi3:mini", "≈ 2.2 GB", LocalizationService.T("CatPhi"))
        };

        _ = RefreshAsync();
        _ = SearchAsync();
    }

    // ==================== Ollama 狀態 ====================

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsChecking))]
    [NotifyPropertyChangedFor(nameof(IsNotInstalled))]
    [NotifyPropertyChangedFor(nameof(IsStopped))]
    [NotifyPropertyChangedFor(nameof(IsRunning))]
    [NotifyCanExecuteChangedFor(nameof(InstallOllamaCommand))]
    [NotifyCanExecuteChangedFor(nameof(StartServerCommand))]
    [NotifyCanExecuteChangedFor(nameof(InstallModelCommand))]
    private OllamaState state = OllamaState.Checking;

    public bool IsChecking => State == OllamaState.Checking;
    public bool IsNotInstalled => State == OllamaState.NotInstalled;
    public bool IsStopped => State == OllamaState.Stopped;
    public bool IsRunning => State == OllamaState.Running;

    /// <summary>狀態文字 (含版本)</summary>
    [ObservableProperty]
    private string statusText = string.Empty;

    /// <summary>Ollama 端點</summary>
    [ObservableProperty]
    private string endpoint = OllamaManager.DefaultEndpoint;

    /// <summary>安裝 / 啟動進行中</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(InstallOllamaCommand))]
    [NotifyCanExecuteChangedFor(nameof(StartServerCommand))]
    private bool isBusy;

    /// <summary>安裝 / 啟動的最新進度文字</summary>
    [ObservableProperty]
    private string busyText = string.Empty;

    /// <summary>操作結果訊息</summary>
    [ObservableProperty]
    private string message = string.Empty;

    [ObservableProperty]
    private bool messageIsError;

    // ==================== 已安裝模型 ====================

    public ObservableCollection<InstalledModelItem> InstalledModels { get; } = new();

    public bool HasNoInstalledModels => InstalledModels.Count == 0;

    /// <summary>AI 助教目前使用的 Ollama 模型</summary>
    [ObservableProperty]
    private string activeModel = string.Empty;

    /// <summary>等待確認刪除的模型</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDeleteConfirmVisible))]
    private InstalledModelItem? pendingDelete;

    public bool IsDeleteConfirmVisible => PendingDelete != null;

    // ==================== 推薦與 Hugging Face ====================

    public IReadOnlyList<CatalogModelItem> Catalog { get; }

    [ObservableProperty]
    private string searchQuery = string.Empty;

    [ObservableProperty]
    private bool isSearching;

    [ObservableProperty]
    private string searchStatus = string.Empty;

    public ObservableCollection<HfModelItem> SearchResults { get; } = new();

    [ObservableProperty]
    private HfModelItem? selectedHfModel;

    public ObservableCollection<QuantItem> Quants { get; } = new();

    [ObservableProperty]
    private bool isLoadingQuants;

    [ObservableProperty]
    private string quantsStatus = string.Empty;

    // ==================== 下載 ====================

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(InstallModelCommand))]
    [NotifyPropertyChangedFor(nameof(IsNotPulling))]
    private bool isPulling;

    public bool IsNotPulling => !IsPulling;

    [ObservableProperty]
    private string pullName = string.Empty;

    [ObservableProperty]
    private string pullStatus = string.Empty;

    [ObservableProperty]
    private double pullPercent;

    [ObservableProperty]
    private bool pullIndeterminate = true;

    // ==================== 偵測 / 安裝 / 啟動 ====================

    /// <summary>重新偵測 Ollama 與已安裝模型</summary>
    [RelayCommand]
    public async Task RefreshAsync()
    {
        State = OllamaState.Checking;
        StatusText = LocalizationService.T("RtDetecting");

        try
        {
            var settings = _settingsService.Load();
            Endpoint = OllamaManager.ResolveEndpoint(settings.OllamaEndpoint);
            ActiveModel = settings.AiProvider == "Ollama" && !settings.UseLocalTransformers ? settings.OllamaModel : string.Empty;

            var version = await OllamaManager.GetVersionAsync(Endpoint, default);
            if (version != null)
            {
                State = OllamaState.Running;
                StatusText = string.Format(LocalizationService.T("OllamaRunningFmt"), version);
                await LoadInstalledAsync();
            }
            else
            {
                _installed = new List<OllamaModelInfo>();
                RebuildInstalled();
                var exe = OllamaManager.FindExecutable();
                State = exe != null ? OllamaState.Stopped : OllamaState.NotInstalled;
                StatusText = LocalizationService.T(exe != null ? "OllamaStoppedText" : "OllamaMissingText");
            }
        }
        catch (Exception ex)
        {
            LoggerService.LogError("偵測 Ollama 失敗", ex);
            State = OllamaState.NotInstalled;
            StatusText = ex.Message;
        }
    }

    private bool CanInstallOllama() => IsNotInstalled && !IsBusy;

    /// <summary>安裝 Ollama (Windows: winget / macOS: Homebrew)</summary>
    [RelayCommand(CanExecute = nameof(CanInstallOllama))]
    private async Task InstallOllamaAsync()
    {
        IsBusy = true;
        SetMessage(string.Empty, false);
        try
        {
            var progress = new Progress<string>(line => BusyText = line);
            var (ok, text) = await OllamaManager.InstallAsync(progress, default);
            if (ok)
            {
                BusyText = LocalizationService.T("OllamaStarting");
                var (started, startText) = await OllamaManager.StartServerAsync(Endpoint, default);
                SetMessage(started ? text : $"{text}\n{startText}", !started);
            }
            else
            {
                SetMessage(text, true);
            }
        }
        catch (Exception ex)
        {
            LoggerService.LogError("安裝 Ollama 失敗", ex);
            SetMessage(string.Format(LocalizationService.T("RtErrorFmt"), ex.Message), true);
        }
        finally
        {
            IsBusy = false;
            BusyText = string.Empty;
        }

        await RefreshAsync();
    }

    private bool CanStartServer() => IsStopped && !IsBusy;

    /// <summary>啟動 Ollama 服務</summary>
    [RelayCommand(CanExecute = nameof(CanStartServer))]
    private async Task StartServerAsync()
    {
        IsBusy = true;
        BusyText = LocalizationService.T("OllamaStarting");
        SetMessage(string.Empty, false);
        try
        {
            var (ok, text) = await OllamaManager.StartServerAsync(Endpoint, default);
            SetMessage(text, !ok);
        }
        catch (Exception ex)
        {
            SetMessage(ex.Message, true);
        }
        finally
        {
            IsBusy = false;
            BusyText = string.Empty;
        }

        await RefreshAsync();
    }

    // ==================== 已安裝模型 ====================

    private async Task LoadInstalledAsync()
    {
        try
        {
            _installed = await OllamaManager.ListModelsAsync(Endpoint, default);
        }
        catch (Exception ex)
        {
            if (ex is not AiException)
            {
                LoggerService.LogError("讀取已安裝模型失敗", ex);
            }

            SetMessage(ex.Message, true);
            _installed = new List<OllamaModelInfo>();
        }

        RebuildInstalled();
    }

    /// <summary>依最新的已安裝清單更新畫面與各處的「已安裝」標記</summary>
    private void RebuildInstalled()
    {
        InstalledModels.Clear();
        foreach (var info in _installed)
        {
            InstalledModels.Add(new InstalledModelItem(info) { IsActive = SameModel(info.Name, ActiveModel) });
        }

        OnPropertyChanged(nameof(HasNoInstalledModels));
        foreach (var item in Catalog)
        {
            item.IsInstalled = IsInstalledModel(item.PullName);
        }

        foreach (var quant in Quants)
        {
            quant.IsInstalled = IsInstalledModel(quant.PullName);
        }
    }

    private bool IsInstalledModel(string pullName) => _installed.Any(m => SameModel(m.Name, pullName));

    /// <summary>模型名稱比對：不分大小寫，省略標籤時視為 :latest</summary>
    private static bool SameModel(string a, string b)
    {
        if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b))
        {
            return false;
        }

        static string Normalize(string name) => (name.Contains(':') ? name : name + ":latest").Trim().ToLowerInvariant();
        return Normalize(a) == Normalize(b);
    }

    /// <summary>把模型設為 AI 助教使用的模型</summary>
    [RelayCommand]
    private void UseModel(InstalledModelItem? item)
    {
        if (item == null)
        {
            return;
        }

        var settings = _settingsService.Load();
        settings.AiProvider = "Ollama";
        settings.UseLocalTransformers = false;
        settings.OllamaModel = item.Name;
        try
        {
            _settingsService.Save(settings);
        }
        catch (Exception ex)
        {
            LoggerService.LogError("儲存使用的模型失敗", ex);
            SetMessage(string.Format(LocalizationService.T("SettingsSaveFailedFmt"), ex.Message), true);
            return;
        }

        ActiveModel = item.Name;
        foreach (var model in InstalledModels)
        {
            model.IsActive = model == item;
        }

        SetMessage(string.Format(LocalizationService.T("LocalUseOkFmt"), item.Name), false);
    }

    /// <summary>要求刪除模型 (先確認)</summary>
    [RelayCommand]
    private void DeleteModel(InstalledModelItem? item) => PendingDelete = item;

    [RelayCommand]
    private void CancelDelete() => PendingDelete = null;

    /// <summary>確認刪除模型 (釋放磁碟空間，之後可重新下載)</summary>
    [RelayCommand]
    private async Task ConfirmDeleteAsync()
    {
        var item = PendingDelete;
        PendingDelete = null;
        if (item == null)
        {
            return;
        }

        try
        {
            await OllamaManager.DeleteAsync(Endpoint, item.Name, default);
            SetMessage(string.Format(LocalizationService.T("LocalDeletedFmt"), item.Name), false);
        }
        catch (Exception ex)
        {
            if (ex is not AiException)
            {
                LoggerService.LogError("刪除模型失敗", ex);
            }

            SetMessage(ex.Message, true);
        }

        await LoadInstalledAsync();
    }

    // ==================== Hugging Face ====================

    /// <summary>搜尋 Hugging Face 上的 GGUF 模型 (空白時顯示最熱門)</summary>
    [RelayCommand]
    private async Task SearchAsync()
    {
        IsSearching = true;
        SearchStatus = string.Empty;
        try
        {
            var models = await HuggingFaceService.SearchAsync(SearchQuery, 24, default);
            SearchResults.Clear();
            foreach (var model in models)
            {
                SearchResults.Add(new HfModelItem(model));
            }

            SearchStatus = models.Count == 0 ? LocalizationService.T("HfNoResults") : string.Empty;
        }
        catch (AiException ex)
        {
            SearchStatus = ex.Message;
        }
        catch (Exception ex)
        {
            LoggerService.LogError("搜尋 Hugging Face 失敗", ex);
            SearchStatus = ex.Message;
        }
        finally
        {
            IsSearching = false;
        }
    }

    partial void OnSelectedHfModelChanged(HfModelItem? value)
    {
        Quants.Clear();
        QuantsStatus = string.Empty;
        _quantCts?.Cancel();
        if (value != null)
        {
            _ = LoadQuantsAsync(value);
        }
        else
        {
            // 取消中的載入不會再重設旗標，這裡直接結束載入狀態
            IsLoadingQuants = false;
        }
    }

    private async Task LoadQuantsAsync(HfModelItem item)
    {
        _quantCts = new CancellationTokenSource();
        var token = _quantCts.Token;
        IsLoadingQuants = true;
        try
        {
            var quants = await HuggingFaceService.GetQuantsAsync(item.Id, token);
            if (token.IsCancellationRequested)
            {
                return;
            }

            // 推薦 Q4_K_M：體積與品質的最佳平衡；沒有時挑 Q4_0
            var recommended = quants.FirstOrDefault(q => q.Label == "Q4_K_M") ?? quants.FirstOrDefault(q => q.Label == "Q4_0");
            foreach (var quant in quants)
            {
                Quants.Add(new QuantItem(item.Id, quant, quant == recommended) { IsInstalled = IsInstalledModel($"hf.co/{item.Id}:{quant.Label}") });
            }

            QuantsStatus = quants.Count == 0 ? LocalizationService.T("HfNoQuants") : string.Empty;
        }
        catch (OperationCanceledException)
        {
            // 已切換到其他模型
        }
        catch (Exception ex)
        {
            if (!token.IsCancellationRequested)
            {
                QuantsStatus = ex.Message;
            }
        }
        finally
        {
            if (!token.IsCancellationRequested)
            {
                IsLoadingQuants = false;
            }
        }
    }

    // ==================== 下載模型 ====================

    private bool CanInstallModel(string? name) => IsRunning && !IsPulling && !string.IsNullOrWhiteSpace(name);

    /// <summary>下載並安裝模型 (參數為 Ollama 模型名稱，Hugging Face 模型為 hf.co/{repo}:{量化})</summary>
    [RelayCommand(CanExecute = nameof(CanInstallModel))]
    private async Task InstallModelAsync(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        IsPulling = true;
        PullName = name;
        PullStatus = LocalizationService.T("PullStarting");
        PullPercent = 0;
        PullIndeterminate = true;
        SetMessage(string.Empty, false);
        _pullCts = new CancellationTokenSource();

        var clock = Stopwatch.StartNew();
        long lastMark = 0;
        long lastCompleted = 0;
        double speed = 0;
        long lastUi = 0;

        try
        {
            // 進度事件在呼叫端執行緒上同步回報 (等待中的 await 會回到 UI 執行緒)，節流到約每 100 毫秒更新一次畫面
            await OllamaManager.PullAsync(Endpoint, name, new SyncProgress(p =>
            {
                if (p.Total > 0)
                {
                    if (clock.ElapsedMilliseconds - lastMark >= 1000)
                    {
                        speed = (p.Completed - lastCompleted) / ((clock.ElapsedMilliseconds - lastMark) / 1000.0);
                        lastMark = clock.ElapsedMilliseconds;
                        lastCompleted = p.Completed;
                    }
                }
                else
                {
                    lastCompleted = 0;
                    lastMark = clock.ElapsedMilliseconds;
                }

                if (clock.ElapsedMilliseconds - lastUi < 100 && p.Status != "success")
                {
                    return;
                }

                lastUi = clock.ElapsedMilliseconds;
                if (p.Total > 0)
                {
                    PullIndeterminate = false;
                    PullPercent = Math.Min(100, p.Completed * 100.0 / p.Total);
                    var speedText = speed > 0 ? $" · {FormatSize((long)speed)}/s" : string.Empty;
                    PullStatus = $"{LocalizationService.T("PullDownloading")} {PullPercent:0}% ({FormatSize(p.Completed)} / {FormatSize(p.Total)}){speedText}";
                }
                else
                {
                    PullIndeterminate = true;
                    PullStatus = TranslateStatus(p.Status);
                }
            }), _pullCts.Token);

            SetMessage(string.Format(LocalizationService.T("PullDoneFmt"), name), false);
            await LoadInstalledAsync();
        }
        catch (OperationCanceledException)
        {
            SetMessage(LocalizationService.T("PullCancelled"), false);
        }
        catch (AiException ex)
        {
            SetMessage(ex.Message, true);
        }
        catch (Exception ex)
        {
            LoggerService.LogError("下載模型失敗", ex);
            SetMessage(ex.Message, true);
        }
        finally
        {
            IsPulling = false;
            _pullCts?.Dispose();
            _pullCts = null;
        }
    }

    /// <summary>取消下載 (已下載的部分會保留，再次安裝時續傳)</summary>
    [RelayCommand]
    private void CancelPull() => _pullCts?.Cancel();

    private static string TranslateStatus(string status)
    {
        if (status.StartsWith("pulling manifest", StringComparison.OrdinalIgnoreCase)) return LocalizationService.T("PullManifest");
        if (status.StartsWith("verifying", StringComparison.OrdinalIgnoreCase)) return LocalizationService.T("PullVerifying");
        if (status.StartsWith("writing", StringComparison.OrdinalIgnoreCase)) return LocalizationService.T("PullWriting");
        if (status == "success") return LocalizationService.T("PullFinished");
        return status;
    }

    private void SetMessage(string text, bool isError)
    {
        Message = text;
        MessageIsError = isError;
    }

    // ==================== 格式化 ====================

    /// <summary>位元組轉為 GB / MB 文字</summary>
    public static string FormatSize(long bytes)
    {
        if (bytes <= 0) return "—";
        if (bytes >= 1L << 30) return $"{bytes / (double)(1L << 30):0.0} GB";
        if (bytes >= 1L << 20) return $"{bytes / (double)(1L << 20):0} MB";
        return $"{bytes / 1024.0:0} KB";
    }

    /// <summary>下載數 / 按讚數縮寫 (553K、1.2M)</summary>
    public static string FormatCount(long count)
    {
        if (count >= 1_000_000) return $"{count / 1_000_000.0:0.#}M";
        if (count >= 1_000) return $"{count / 1_000.0:0.#}K";
        return count.ToString();
    }

    /// <summary>同步回報的 IProgress (Progress&lt;T&gt; 會另外排程，節流計時會失準)</summary>
    private sealed class SyncProgress : IProgress<PullProgress>
    {
        private readonly Action<PullProgress> _handler;

        public SyncProgress(Action<PullProgress> handler) => _handler = handler;

        public void Report(PullProgress value) => _handler(value);
    }
}
