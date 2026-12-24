using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace B3.Services;

/// <summary>
/// 檢查 GitHub 上是否有新版本 - 只在使用者按下按鈕時連線，不自動下載或安裝
/// 連結: SettingsViewModel (設定 → 關於)
/// </summary>
public static class UpdateService
{
    public const string ReleasesUrl = "https://github.com/Kevin99872/EZCS/releases/latest";
    public const string IssuesUrl = "https://github.com/Kevin99872/EZCS/issues";
    private const string LatestApiUrl = "https://api.github.com/repos/Kevin99872/EZCS/releases/latest";

    /// <summary>取得最新版本號，例如 2.1.0</summary>
    public static async Task<Version> GetLatestVersionAsync(HttpMessageHandler? handler = null, CancellationToken cancellationToken = default)
    {
        using var client = new HttpClient(handler ?? new HttpClientHandler()) { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd(AppInfo.UserAgent);
        using var response = await client.GetAsync(LatestApiUrl, cancellationToken);
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        return Version.Parse(json.RootElement.GetProperty("tag_name").GetString()!.TrimStart('v', 'V'));
    }
}
