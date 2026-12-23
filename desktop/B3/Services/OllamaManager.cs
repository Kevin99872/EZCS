using B3.Localization;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace B3.Services;

/// <summary>Ollama 已安裝的模型</summary>
public sealed record OllamaModelInfo(string Name, long Size, DateTime Modified, string ParameterSize, string Quantization);

/// <summary>模型拉取進度 (Total 為 0 表示該階段沒有大小資訊，例如 verifying)</summary>
public sealed record PullProgress(string Status, long Total, long Completed);

/// <summary>
/// Ollama 管理服務 - 偵測 / 啟動 / 安裝 Ollama，列出、拉取、刪除模型
/// 模型可直接用 Ollama 名稱 (qwen2.5-coder:7b) 或 Hugging Face GGUF (hf.co/{repo}:{量化}) 拉取
/// 連結: LocalLlmViewModel / AiChatService.TestConnectionAsync
/// </summary>
public static class OllamaManager
{
    public const string DefaultEndpoint = "http://localhost:11434";

    private static readonly HttpClient Http = new() { Timeout = Timeout.InfiniteTimeSpan };

    private static string T(string key) => LocalizationService.T(key);

    /// <summary>端點為空時使用預設值</summary>
    public static string ResolveEndpoint(string? endpoint) =>
        string.IsNullOrWhiteSpace(endpoint) ? DefaultEndpoint : AiChatService.NormalizeEndpoint(endpoint);

    // ==================== 偵測 ====================

    /// <summary>找出本機 ollama 執行檔，找不到回傳 null</summary>
    public static string? FindExecutable()
    {
        var candidates = new List<string>();
        candidates.AddRange(RuntimeInstallerService.ResolveOnPath("ollama"));

        if (OperatingSystem.IsWindows())
        {
            candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Ollama", "ollama.exe"));
            candidates.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Ollama", "ollama.exe"));
        }
        else if (OperatingSystem.IsMacOS())
        {
            candidates.AddRange(new[] { "/usr/local/bin/ollama", "/opt/homebrew/bin/ollama", "/Applications/Ollama.app/Contents/Resources/ollama" });
        }
        else
        {
            candidates.AddRange(new[] { "/usr/local/bin/ollama", "/usr/bin/ollama" });
        }

        return candidates.FirstOrDefault(File.Exists);
    }

    /// <summary>取得 Ollama 服務版本；服務沒有執行時回傳 null</summary>
    public static async Task<string?> GetVersionAsync(string endpoint, CancellationToken ct)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(4));
            using var response = await Http.GetAsync(ResolveEndpoint(endpoint) + "/api/version", timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            return doc.RootElement.TryGetProperty("version", out var v) ? v.GetString() ?? "?" : "?";
        }
        catch (Exception ex) when (IsConnectionError(ex) || ex is OperationCanceledException)
        {
            if (ct.IsCancellationRequested)
            {
                throw;
            }

            return null;
        }
    }

    /// <summary>連線失敗、中途斷線、端點格式錯誤或回應內容不符預期 (都視為服務無法使用)</summary>
    private static bool IsConnectionError(Exception ex) =>
        ex is HttpRequestException or IOException or JsonException or InvalidOperationException or NotSupportedException or UriFormatException;

    // ==================== 模型 ====================

    /// <summary>列出已安裝模型 (服務沒有執行時丟出 AiException)</summary>
    public static async Task<List<OllamaModelInfo>> ListModelsAsync(string endpoint, CancellationToken ct)
    {
        endpoint = ResolveEndpoint(endpoint);
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(10));
            using var response = await Http.GetAsync(endpoint + "/api/tags", timeout.Token);
            response.EnsureSuccessStatusCode();

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var list = new List<OllamaModelInfo>();
            // 沒有任何模型時，舊版 Ollama 會回傳 "models": null
            if (doc.RootElement.TryGetProperty("models", out var models) && models.ValueKind == JsonValueKind.Array)
            {
                foreach (var m in models.EnumerateArray())
                {
                    var name = m.TryGetProperty("name", out var n) ? n.GetString() ?? string.Empty : string.Empty;
                    var size = m.TryGetProperty("size", out var s) && s.ValueKind == JsonValueKind.Number ? s.GetInt64() : 0;
                    var modified = m.TryGetProperty("modified_at", out var md) && md.ValueKind == JsonValueKind.String && md.TryGetDateTime(out var dt) ? dt : DateTime.MinValue;
                    string parameter = string.Empty, quant = string.Empty;
                    if (m.TryGetProperty("details", out var details) && details.ValueKind == JsonValueKind.Object)
                    {
                        parameter = details.TryGetProperty("parameter_size", out var ps) ? ps.GetString() ?? string.Empty : string.Empty;
                        quant = details.TryGetProperty("quantization_level", out var q) ? q.GetString() ?? string.Empty : string.Empty;
                    }

                    if (name.Length > 0)
                    {
                        list.Add(new OllamaModelInfo(name, size, modified, parameter, quant));
                    }
                }
            }

            return list.OrderByDescending(m => m.Modified).ToList();
        }
        catch (Exception ex) when (IsConnectionError(ex) || ex is OperationCanceledException && !ct.IsCancellationRequested)
        {
            throw new AiException(string.Format(T("AiConnectFailedFmt"), "Ollama", endpoint, ex.InnerException?.Message ?? ex.Message), ex);
        }
    }

    /// <summary>
    /// 拉取 (下載) 模型。進度以 NDJSON 串流回報；失敗丟出 AiException，取消丟出 OperationCanceledException
    /// 中斷後再次拉取同一個模型會從已下載的部分續傳
    /// </summary>
    public static async Task PullAsync(string endpoint, string model, IProgress<PullProgress>? progress, CancellationToken ct)
    {
        endpoint = ResolveEndpoint(endpoint);
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint + "/api/pull")
        {
            Content = new StringContent(JsonSerializer.Serialize(new { model, stream = true }), Encoding.UTF8, "application/json")
        };

        try
        {
            using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                throw new AiException(ReadError(body) ?? $"HTTP {(int)response.StatusCode}");
            }

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            string? line;
            var succeeded = false;
            while ((line = await reader.ReadLineAsync(ct)) != null)
            {
                if (line.Length == 0)
                {
                    continue;
                }

                using var doc = JsonDocument.Parse(line);
                var root = doc.RootElement;
                if (root.TryGetProperty("error", out var error))
                {
                    throw new AiException(error.ToString());
                }

                var status = root.TryGetProperty("status", out var st) ? st.GetString() ?? string.Empty : string.Empty;
                var total = root.TryGetProperty("total", out var t) ? t.GetInt64() : 0;
                var completed = root.TryGetProperty("completed", out var c) ? c.GetInt64() : 0;
                progress?.Report(new PullProgress(status, total, completed));
                succeeded |= status == "success";
            }

            if (!succeeded)
            {
                throw new AiException(T("OllamaPullIncomplete"));
            }
        }
        catch (Exception ex) when (IsConnectionError(ex))
        {
            throw new AiException(string.Format(T("AiConnectFailedFmt"), "Ollama", endpoint, ex.InnerException?.Message ?? ex.Message), ex);
        }
    }

    /// <summary>刪除已安裝模型</summary>
    public static async Task DeleteAsync(string endpoint, string model, CancellationToken ct)
    {
        endpoint = ResolveEndpoint(endpoint);
        using var request = new HttpRequestMessage(HttpMethod.Delete, endpoint + "/api/delete")
        {
            Content = new StringContent(JsonSerializer.Serialize(new { model }), Encoding.UTF8, "application/json")
        };

        try
        {
            using var response = await Http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                throw new AiException(ReadError(await response.Content.ReadAsStringAsync(ct)) ?? $"HTTP {(int)response.StatusCode}");
            }
        }
        catch (Exception ex) when (IsConnectionError(ex))
        {
            throw new AiException(string.Format(T("AiConnectFailedFmt"), "Ollama", endpoint, ex.InnerException?.Message ?? ex.Message), ex);
        }
    }

    private static string? ReadError(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            return doc.RootElement.TryGetProperty("error", out var e) ? e.ToString() : null;
        }
        catch (JsonException)
        {
            return string.IsNullOrWhiteSpace(body) ? null : body.Trim();
        }
    }

    // ==================== 安裝與啟動 ====================

    /// <summary>
    /// 安裝 Ollama：Windows 使用 winget (Ollama.Ollama)、macOS 使用 Homebrew；Linux 請依官網指令手動安裝
    /// progress 回報安裝程式輸出的最新一行
    /// </summary>
    public static async Task<(bool Ok, string Message)> InstallAsync(IProgress<string>? progress, CancellationToken ct)
    {
        var existing = FindExecutable();
        if (existing != null)
        {
            return (true, string.Format(T("RtFoundFmt"), existing));
        }

        string fileName, args;
        if (OperatingSystem.IsWindows())
        {
            fileName = "winget";
            args = "install --id Ollama.Ollama -e --silent --disable-interactivity --accept-source-agreements --accept-package-agreements";
        }
        else if (OperatingSystem.IsMacOS())
        {
            fileName = "brew";
            args = "install ollama";
        }
        else
        {
            return (false, T("OllamaManualInstall"));
        }

        if (!await RuntimeInstallerService.IsCommandAvailableAsync(fileName, "--version", ct))
        {
            return (false, string.Format(T("RtNoPackageManagerFmt"), fileName, "https://ollama.com/download"));
        }

        progress?.Report(string.Format(T("RtInstallingFmt"), fileName, args));
        var (exitCode, output) = await RuntimeInstallerService.RunAsync(fileName, args, TimeSpan.FromMinutes(30), line => progress?.Report(line), ct);

        var installed = FindExecutable();
        if (installed != null)
        {
            return (true, string.Format(T("RtInstalledFmt"), installed));
        }

        var last = output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.Trim()).LastOrDefault(l => l.Length > 0) ?? string.Empty;
        return (false, string.Format(T("RtInstallFailedFmt"), exitCode, last));
    }

    /// <summary>啟動 Ollama 服務並等待可用。已在執行時直接回傳成功</summary>
    public static async Task<(bool Ok, string Message)> StartServerAsync(string endpoint, CancellationToken ct)
    {
        endpoint = ResolveEndpoint(endpoint);
        if (await GetVersionAsync(endpoint, ct) is { } running)
        {
            return (true, string.Format(T("OllamaRunningFmt"), running));
        }

        var exe = FindExecutable();
        if (exe == null)
        {
            return (false, T("OllamaNotInstalledHint"));
        }

        var psi = new ProcessStartInfo(exe, "serve")
        {
            UseShellExecute = false,
            CreateNoWindow = true
        };

        // 端點不是預設埠時，讓 serve 監聽同一個位址
        if (Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) && uri.Port != 11434)
        {
            psi.Environment["OLLAMA_HOST"] = $"{uri.Host}:{uri.Port}";
        }

        Process? process;
        try
        {
            process = Process.Start(psi);
        }
        catch (Exception ex)
        {
            return (false, string.Format(T("OllamaStartFailedFmt"), ex.Message));
        }

        for (var i = 0; i < 50; i++)
        {
            await Task.Delay(500, ct);
            if (await GetVersionAsync(endpoint, ct) is { } version)
            {
                return (true, string.Format(T("OllamaRunningFmt"), version));
            }

            if (process != null && process.HasExited)
            {
                // 已有另一個實例佔用埠時，後來啟動的會立刻結束：再檢查一次是否已可連線
                return await GetVersionAsync(endpoint, ct) is { } v
                    ? (true, string.Format(T("OllamaRunningFmt"), v))
                    : (false, string.Format(T("OllamaStartFailedFmt"), $"exit {process.ExitCode}"));
            }
        }

        return (false, string.Format(T("OllamaStartFailedFmt"), T("AiTimeout")));
    }
}
