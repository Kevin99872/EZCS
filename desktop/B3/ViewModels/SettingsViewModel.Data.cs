using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using B3.Localization;
using B3.Services;
using System;
using System.Threading.Tasks;

namespace B3.ViewModels;

/// <summary>
/// 設定頁的資料管理、確認對話框與關於頁操作
/// 連結: UserDataService / UpdateService；檔案選擇與開啟網址由 SettingsView 提供
/// </summary>
public partial class SettingsViewModel
{
    /// <summary>選擇儲存位置 (參數: 建議檔名)；取消時回傳 null。由 SettingsView 設定</summary>
    public Func<string, Task<string?>>? PickSavePath { get; set; }

    /// <summary>選擇要還原的備份檔；取消時回傳 null。由 SettingsView 設定</summary>
    public Func<Task<string?>>? PickBackupFile { get; set; }

    /// <summary>以檔案總管開啟資料夾。由 SettingsView 設定</summary>
    public Func<string, Task>? OpenFolder { get; set; }

    /// <summary>以系統瀏覽器開啟網址。由 SettingsView 設定</summary>
    public Func<string, Task>? OpenUrl { get; set; }

    /// <summary>取得最新版本 (測試時可替換，避免連線)</summary>
    public Func<Task<Version>> FetchLatestVersion { get; set; } = () => UpdateService.GetLatestVersionAsync();

    /// <summary>資料管理的執行結果</summary>
    [ObservableProperty]
    private string dataStatus = string.Empty;

    /// <summary>檢查更新的結果</summary>
    [ObservableProperty]
    private string updateStatus = string.Empty;

    /// <summary>等待使用者確認的操作說明；空字串表示沒有對話框</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsConfirmVisible))]
    private string confirmText = string.Empty;

    public bool IsConfirmVisible => ConfirmText.Length > 0;

    private Func<Task>? _confirmedAction;

    /// <summary>執行資料管理操作 (參數: DataActionItem.Key)</summary>
    [RelayCommand]
    public async Task RunDataActionAsync(string key)
    {
        switch (key)
        {
            case "export":
                await RunAndReportAsync(async () =>
                {
                    var path = await PickPathAsync($"ezcs-records-{DateTime.Now:yyyyMMdd}.csv");
                    return path == null ? null : string.Format(LocalizationService.T("DaExportedFmt"), await UserDataService.ExportRecordsAsync(path), path);
                });
                break;
            case "backup":
                await RunAndReportAsync(async () =>
                {
                    var path = await PickPathAsync($"ezcs-backup-{DateTime.Now:yyyyMMdd}.db");
                    if (path == null)
                    {
                        return null;
                    }

                    await UserDataService.BackupDatabaseAsync(path);
                    return string.Format(LocalizationService.T("DaBackedUpFmt"), path);
                });
                break;
            case "restore":
                DataStatus = string.Empty;
                if (await (PickBackupFile?.Invoke() ?? Task.FromResult<string?>(null)) is { } backup)
                {
                    AskConfirm("DaRestoreConfirm", () => RunAndReportAsync(async () =>
                    {
                        var safetyCopy = await UserDataService.RestoreDatabaseAsync(backup);
                        RefreshLastUpdated();
                        return string.Format(LocalizationService.T("DaRestoredFmt"), safetyCopy);
                    }));
                }
                break;
            case "clear":
                await RunAndReportAsync(async () =>
                    string.Format(LocalizationService.T("DaClearedFmt"), await UserDataService.ClearCacheAsync() / 1048576.0));
                break;
            case "reset":
                AskConfirm("DaResetConfirm", () => RunAndReportAsync(async () =>
                    string.Format(LocalizationService.T("DaResetDoneFmt"), await UserDataService.ResetProgressAsync())));
                break;
        }
    }

    /// <summary>恢復預設前先確認</summary>
    [RelayCommand]
    public void RequestResetSettings() => AskConfirm("RestoreDefaultsConfirm", () =>
    {
        ResetSettings();
        return Task.CompletedTask;
    });

    private void AskConfirm(string textKey, Func<Task> action)
    {
        _confirmedAction = action;
        ConfirmText = LocalizationService.T(textKey);
    }

    [RelayCommand]
    public async Task ConfirmAsync()
    {
        var action = _confirmedAction;
        CancelConfirm();
        if (action != null)
        {
            await action();
        }
    }

    [RelayCommand]
    public void CancelConfirm()
    {
        _confirmedAction = null;
        ConfirmText = string.Empty;
    }

    private Task<string?> PickPathAsync(string suggestedName) => PickSavePath?.Invoke(suggestedName) ?? Task.FromResult<string?>(null);

    /// <summary>執行操作並顯示結果；action 回傳 null 表示使用者取消</summary>
    private async Task RunAndReportAsync(Func<Task<string?>> action)
    {
        DataStatus = string.Empty;
        try
        {
            DataStatus = await action() ?? string.Empty;
        }
        catch (Exception ex)
        {
            LoggerService.LogError("資料管理操作失敗", ex);
            DataStatus = string.Format(LocalizationService.T("DaFailedFmt"), ex.Message);
        }
    }

    /// <summary>檢查更新；有新版本時開啟下載頁，不自動下載</summary>
    [RelayCommand]
    public async Task CheckUpdatesAsync()
    {
        UpdateStatus = LocalizationService.T("UpdateChecking");
        try
        {
            var latest = await FetchLatestVersion();
            if (latest <= Version.Parse(AppInfo.Version))
            {
                UpdateStatus = LocalizationService.T("UpdateLatest");
                return;
            }

            await (OpenUrl?.Invoke(UpdateService.ReleasesUrl) ?? Task.CompletedTask);
            UpdateStatus = string.Format(LocalizationService.T("UpdateAvailableFmt"), latest);
        }
        catch (Exception ex)
        {
            LoggerService.LogError("檢查更新失敗", ex);
            UpdateStatus = string.Format(LocalizationService.T("UpdateFailedFmt"), ex.Message);
        }
    }

    /// <summary>開啟問題回報頁</summary>
    [RelayCommand]
    public Task SendFeedbackAsync() => OpenUrl?.Invoke(UpdateService.IssuesUrl) ?? Task.CompletedTask;

    /// <summary>開啟記錄檔資料夾 (回報問題時可附上)</summary>
    [RelayCommand]
    public Task OpenLogsAsync() => OpenFolder?.Invoke(LoggerService.LogDirectory) ?? Task.CompletedTask;

    private void RefreshLastUpdated()
    {
        try
        {
            LastSyncDate = UserDataService.GetLastUpdated()?.ToString("yyyy-MM-dd") ?? LocalizationService.T("NoBankYet");
        }
        catch (Exception ex)
        {
            LoggerService.LogError("讀取題庫更新時間失敗", ex);
            LastSyncDate = "-";
        }
    }
}
