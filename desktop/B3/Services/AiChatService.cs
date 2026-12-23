using B3.Localization;
using B3.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace B3.Services;

/// <summary>對話中的一則訊息 (Role: user / assistant)</summary>
public sealed record ChatTurn(string Role, string Content);

/// <summary>AI 服務種類</summary>
public enum AiKind
{
    /// <summary>本機 Ollama (/api/chat)</summary>
    Ollama,
    /// <summary>OpenAI 與所有相容 API (LM Studio、vLLM、OpenRouter、Groq ...)</summary>
    OpenAiCompatible,
    /// <summary>Anthropic Claude (/v1/messages)</summary>
    Claude,
    /// <summary>以本機 Python transformers 執行</summary>
    LocalTransformers
}

/// <summary>解析後的 AI 連線目標</summary>
/// <param name="Key">供應商鍵值 (Ollama / OpenAI / Claude / custom:{id})</param>
/// <param name="Extra">本地 Transformers 時為 Python 路徑</param>
/// <param name="RequireKey">是否必須填 API Key (自訂的相容服務如 LM Studio 可不填)</param>
public sealed record AiTarget(AiKind Kind, string Key, string DisplayName, string Endpoint, string ApiKey, string Model, bool RequireKey, string Extra = "")
{
    /// <summary>顯示用標籤，例如「Ollama · qwen2.5-coder:7b」</summary>
    public string Label => string.IsNullOrWhiteSpace(Model) ? DisplayName : $"{DisplayName} · {Model}";

    /// <summary>record 預設會列出所有欄位 (含 API Key)，改為只輸出標籤，避免寫進日誌</summary>
    public override string ToString() => Label;
}

/// <summary>AI 呼叫失敗 - Message 已是可直接顯示給使用者的說明</summary>
public sealed class AiException : Exception
{
    public AiException(string message, Exception? inner = null) : base(message, inner)
    {
    }
}

/// <summary>
/// AI 對話服務 - 統一多家供應商的多輪對話，並以串流回傳內容
/// 連結: AiChatViewModel (聊天室) / OllamaService (舊式單次問答) / SettingsViewModel (測試連線)
/// </summary>
public static class AiChatService
{
    /// <summary>共用 HttpClient (不設總逾時，串流回答可能很久；等待回應標頭另有逾時)</summary>
    private static readonly HttpClient Http = CreateClient();

    /// <summary>等待伺服器開始回應的上限 (本機模型首次載入可能要一兩分鐘)</summary>
    private static readonly TimeSpan HeaderTimeout = TimeSpan.FromMinutes(5);

    private static HttpClient CreateClient()
    {
        var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = Timeout.InfiniteTimeSpan
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd(AppInfo.UserAgent);
        return client;
    }

    private static string T(string key) => LocalizationService.T(key);

    // ==================== 目標解析 ====================

    /// <summary>依設定決定要連哪個 AI 服務</summary>
    public static AiTarget ResolveTarget(AppSettings s)
    {
        var provider = s.AiProvider ?? "Ollama";

        if (provider.StartsWith("custom:", StringComparison.OrdinalIgnoreCase))
        {
            var id = provider["custom:".Length..];
            var custom = s.CustomAiProviders?.FirstOrDefault(c => c.Id == id);
            if (custom != null)
            {
                return new AiTarget(AiKind.OpenAiCompatible, provider, string.IsNullOrWhiteSpace(custom.Name) ? T("AiCustomDefaultName") : custom.Name.Trim(),
                    NormalizeEndpoint(custom.Endpoint), (custom.ApiKey ?? string.Empty).Trim(), (custom.Model ?? string.Empty).Trim(), false);
            }

            // 自訂供應商已被刪除：退回 Ollama，避免整個 AI 功能失效
            provider = "Ollama";
        }

        switch (provider)
        {
            case "OpenAI":
                return new AiTarget(AiKind.OpenAiCompatible, "OpenAI", "OpenAI", NormalizeEndpoint(s.OpenAiEndpoint),
                    (s.OpenAiApiKey ?? string.Empty).Trim(), (s.OpenAiModel ?? string.Empty).Trim(), true);
            case "Claude":
                return new AiTarget(AiKind.Claude, "Claude", "Claude", NormalizeEndpoint(s.ClaudeEndpoint),
                    (s.ClaudeApiKey ?? string.Empty).Trim(), (s.ClaudeModel ?? string.Empty).Trim(), true);
            default:
                if (s.UseLocalTransformers && !string.IsNullOrWhiteSpace(s.LocalTransformersModelPath))
                {
                    return new AiTarget(AiKind.LocalTransformers, "Ollama", "Transformers", s.LocalTransformersModelPath.Trim(),
                        string.Empty, s.LocalTransformersModelPath.Trim(), false, s.PythonPath);
                }

                return new AiTarget(AiKind.Ollama, "Ollama", "Ollama", NormalizeEndpoint(s.OllamaEndpoint),
                    string.Empty, (s.OllamaModel ?? string.Empty).Trim(), false);
        }
    }

    /// <summary>去除結尾斜線；使用者誤貼完整路徑 (/chat/completions) 時一併去掉</summary>
    public static string NormalizeEndpoint(string? endpoint)
    {
        var value = (endpoint ?? string.Empty).Trim().TrimEnd('/');
        foreach (var suffix in new[] { "/chat/completions", "/api/chat", "/v1/messages" })
        {
            if (value.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                value = value[..^suffix.Length];
            }
        }

        return value;
    }

    // ==================== 對話 ====================

    /// <summary>
    /// 送出對話並取得完整回答
    /// onDelta: 每收到一段新內容就以「目前累積的全文」呼叫 (在呼叫端的執行緒上，可直接更新畫面)
    /// 失敗時丟出 AiException；使用者取消時丟出 OperationCanceledException
    /// </summary>
    public static Task<string> ChatAsync(AppSettings settings, IReadOnlyList<ChatTurn> history, string? system, Action<string>? onDelta, CancellationToken ct) =>
        ChatAsync(ResolveTarget(settings), history, system, onDelta, ct);

    public static async Task<string> ChatAsync(AiTarget target, IReadOnlyList<ChatTurn> history, string? system, Action<string>? onDelta, CancellationToken ct)
    {
        var turns = NormalizeHistory(history);
        if (turns.Count == 0)
        {
            throw new AiException(T("AiEmptyMessage"));
        }

        if (target.Kind != AiKind.LocalTransformers && string.IsNullOrWhiteSpace(target.Endpoint))
        {
            throw new AiException(string.Format(T("AiNoEndpointFmt"), target.DisplayName));
        }

        if (target.RequireKey && string.IsNullOrWhiteSpace(target.ApiKey))
        {
            throw new AiException(string.Format(T("AiNoKeyFmt"), target.DisplayName));
        }

        if (string.IsNullOrWhiteSpace(target.Model))
        {
            throw new AiException(string.Format(T("AiNoModelFmt"), target.DisplayName));
        }

        try
        {
            return target.Kind switch
            {
                AiKind.Ollama => await ChatOllamaAsync(target, turns, system, onDelta, ct),
                AiKind.Claude => await ChatClaudeAsync(target, turns, system, onDelta, ct),
                AiKind.LocalTransformers => await ChatTransformersAsync(target, turns, system, onDelta, ct),
                _ => await ChatOpenAiAsync(target, turns, system, onDelta, ct)
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // 串流中途斷線、端點格式錯誤、回應型別不符等也一律轉成 AiException；
            // 服務可能在任何錯誤訊息中回傳金鑰原文，統一在這裡遮蔽
            var message = ex is AiException
                ? ex.Message
                : string.Format(T("AiConnectFailedFmt"), target.DisplayName, target.Endpoint, ex.InnerException?.Message ?? ex.Message);
            var masked = MaskKey(message, target.ApiKey);
            if (ex is AiException && masked == message)
            {
                throw;
            }

            throw new AiException(masked, masked == message ? ex : null);
        }
    }

    private static string MaskKey(string text, string apiKey) =>
        apiKey.Length >= 8 ? text.Replace(apiKey, "***", StringComparison.Ordinal) : text;

    /// <summary>取出錯誤欄位；部分相容服務在正常回應中也會帶 "error": null，不可當成失敗</summary>
    private static bool TryGetError(JsonElement root, out JsonElement error) =>
        root.TryGetProperty("error", out error) && error.ValueKind != JsonValueKind.Null;

    /// <summary>
    /// 整理對話紀錄：移除空訊息、合併連續相同角色、開頭必須是使用者
    /// (Claude 要求 user / assistant 嚴格交替且以 user 開頭，其他服務也較穩定)
    /// </summary>
    private static List<ChatTurn> NormalizeHistory(IReadOnlyList<ChatTurn> history)
    {
        var result = new List<ChatTurn>();
        foreach (var turn in history)
        {
            if (string.IsNullOrWhiteSpace(turn.Content))
            {
                continue;
            }

            var role = turn.Role == "assistant" ? "assistant" : "user";
            if (result.Count == 0 && role == "assistant")
            {
                continue;
            }

            if (result.Count > 0 && result[^1].Role == role)
            {
                result[^1] = result[^1] with { Content = result[^1].Content + "\n\n" + turn.Content };
            }
            else
            {
                result.Add(new ChatTurn(role, turn.Content));
            }
        }

        return result;
    }

    private static List<object> BuildMessages(string? system, List<ChatTurn> turns)
    {
        var messages = new List<object>();
        if (!string.IsNullOrWhiteSpace(system))
        {
            messages.Add(new { role = "system", content = system });
        }

        messages.AddRange(turns.Select(t => (object)new { role = t.Role, content = t.Content }));
        return messages;
    }

    // ==================== Ollama ====================

    private static async Task<string> ChatOllamaAsync(AiTarget t, List<ChatTurn> turns, string? system, Action<string>? onDelta, CancellationToken ct)
    {
        var payload = new { model = t.Model, messages = BuildMessages(system, turns), stream = true };
        using var request = new HttpRequestMessage(HttpMethod.Post, t.Endpoint + "/api/chat") { Content = JsonBody(payload) };
        using var response = await SendAsync(request, t, ct);
        await EnsureSuccessAsync(response, t, ct);

        var sb = new StringBuilder();
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        string? line;
        while ((line = await reader.ReadLineAsync(ct)) != null)
        {
            if (line.Length == 0)
            {
                continue;
            }

            using var doc = ParseJson(line);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            if (TryGetError(root, out var error))
            {
                throw new AiException(ErrorText(error));
            }

            if (root.TryGetProperty("message", out var message)
                && message.ValueKind == JsonValueKind.Object
                && message.TryGetProperty("content", out var content)
                && content.GetString() is { Length: > 0 } delta)
            {
                sb.Append(delta);
                onDelta?.Invoke(sb.ToString());
            }

            if (root.TryGetProperty("done", out var done) && done.ValueKind == JsonValueKind.True)
            {
                break;
            }
        }

        return sb.ToString();
    }

    // ==================== OpenAI 與相容服務 ====================

    private static async Task<string> ChatOpenAiAsync(AiTarget t, List<ChatTurn> turns, string? system, Action<string>? onDelta, CancellationToken ct)
    {
        var payload = new { model = t.Model, messages = BuildMessages(system, turns), stream = true };
        using var request = new HttpRequestMessage(HttpMethod.Post, t.Endpoint + "/chat/completions") { Content = JsonBody(payload) };

        // 金鑰只掛在這一次的請求上：掛在共用 HttpClient 的預設標頭會跟著送到之後呼叫的其他端點
        if (!string.IsNullOrWhiteSpace(t.ApiKey))
        {
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", t.ApiKey);
        }

        using var response = await SendAsync(request, t, ct);
        await EnsureSuccessAsync(response, t, ct);

        var sb = new StringBuilder();
        await using var stream = await response.Content.ReadAsStreamAsync(ct);

        // 部分相容服務忽略 stream 參數，直接回傳完整 JSON
        if (response.Content.Headers.ContentType?.MediaType?.Contains("event-stream", StringComparison.OrdinalIgnoreCase) != true)
        {
            string text;
            try
            {
                using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
                text = ReadOpenAiMessage(doc.RootElement);
            }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException or KeyNotFoundException or IndexOutOfRangeException)
            {
                throw new AiException(string.Format(T("AiHttpErrorFmt"), t.DisplayName, (int)response.StatusCode, "invalid response"), ex);
            }

            onDelta?.Invoke(text);
            return text;
        }

        await foreach (var (_, data) in ReadSseAsync(stream, ct))
        {
            if (data == "[DONE]")
            {
                break;
            }

            using var doc = ParseJson(data);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            if (TryGetError(root, out var error))
            {
                throw new AiException(ErrorText(error));
            }

            if (root.TryGetProperty("choices", out var choices) && choices.ValueKind == JsonValueKind.Array && choices.GetArrayLength() > 0
                && choices[0].TryGetProperty("delta", out var deltaObj)
                && deltaObj.ValueKind == JsonValueKind.Object
                && deltaObj.TryGetProperty("content", out var content)
                && content.ValueKind == JsonValueKind.String
                && content.GetString() is { Length: > 0 } delta)
            {
                sb.Append(delta);
                onDelta?.Invoke(sb.ToString());
            }
        }

        return sb.ToString();
    }

    private static string ReadOpenAiMessage(JsonElement root)
    {
        if (TryGetError(root, out var error))
        {
            throw new AiException(ErrorText(error));
        }

        return root.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()?.Trim() ?? string.Empty;
    }

    // ==================== Claude ====================

    private static async Task<string> ChatClaudeAsync(AiTarget t, List<ChatTurn> turns, string? system, Action<string>? onDelta, CancellationToken ct)
    {
        var body = new Dictionary<string, object?>
        {
            ["model"] = t.Model,
            ["max_tokens"] = 4096,
            ["stream"] = true,
            ["messages"] = turns.Select(x => new { role = x.Role, content = x.Content }).ToList()
        };
        if (!string.IsNullOrWhiteSpace(system))
        {
            body["system"] = system;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, t.Endpoint + "/v1/messages") { Content = JsonBody(body) };
        // 每次請求各自設定標頭：用預設標頭 Add 會在每次呼叫時重複累加，第二次起認證標頭就是錯的
        request.Headers.Add("x-api-key", t.ApiKey);
        request.Headers.Add("anthropic-version", "2023-06-01");

        using var response = await SendAsync(request, t, ct);
        await EnsureSuccessAsync(response, t, ct);

        var sb = new StringBuilder();
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        await foreach (var (_, data) in ReadSseAsync(stream, ct))
        {
            using var doc = ParseJson(data);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            var type = root.TryGetProperty("type", out var typeProp) ? typeProp.GetString() : null;

            if (type == "error")
            {
                throw new AiException(root.TryGetProperty("error", out var error) ? ErrorText(error) : data);
            }

            if (type == "content_block_delta"
                && root.TryGetProperty("delta", out var delta)
                && delta.TryGetProperty("text", out var text)
                && text.GetString() is { Length: > 0 } piece)
            {
                sb.Append(piece);
                onDelta?.Invoke(sb.ToString());
            }

            if (type == "message_stop")
            {
                break;
            }
        }

        return sb.ToString();
    }

    // ==================== 本地 Transformers ====================

    private static async Task<string> ChatTransformersAsync(AiTarget t, List<ChatTurn> turns, string? system, Action<string>? onDelta, CancellationToken ct)
    {
        // transformers 的 text-generation 只吃單一提示文字，把對話攤平
        var prompt = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(system))
        {
            prompt.AppendLine(system).AppendLine();
        }

        foreach (var turn in turns)
        {
            prompt.AppendLine(turn.Role == "user" ? "User:" : "Assistant:").AppendLine(turn.Content).AppendLine();
        }

        prompt.Append("Assistant:");

        const string code = @"import sys
from transformers import pipeline
model = sys.argv[1] if len(sys.argv) > 1 else None
prompt = sys.stdin.read()
gen = pipeline('text-generation', model=model) if model else pipeline('text-generation')
out = gen(prompt, max_new_tokens=512, do_sample=False, return_full_text=False)[0].get('generated_text', '')
print(out)
";

        var tempPath = Path.Combine(Path.GetTempPath(), $"b3_tf_runner_{Guid.NewGuid():N}.py");
        await File.WriteAllTextAsync(tempPath, code, new UTF8Encoding(false), ct);
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = string.IsNullOrWhiteSpace(t.Extra) ? "python" : t.Extra,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardInputEncoding = new UTF8Encoding(false),
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            psi.ArgumentList.Add(tempPath);
            psi.ArgumentList.Add(t.Model);
            psi.Environment["PYTHONIOENCODING"] = "utf-8";

            using var proc = Process.Start(psi) ?? throw new AiException(T("AiTransformersStartFailed"));
            await proc.StandardInput.WriteAsync(prompt.ToString());
            proc.StandardInput.Close();

            var outputTask = proc.StandardOutput.ReadToEndAsync(ct);
            var errorTask = proc.StandardError.ReadToEndAsync(ct);
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeout.CancelAfter(TimeSpan.FromMinutes(10));
                await proc.WaitForExitAsync(timeout.Token);
            }
            catch (OperationCanceledException)
            {
                try { proc.Kill(true); } catch { /* ignore */ }
                _ = outputTask.ContinueWith(x => _ = x.Exception, TaskContinuationOptions.OnlyOnFaulted);
                _ = errorTask.ContinueWith(x => _ = x.Exception, TaskContinuationOptions.OnlyOnFaulted);
                if (ct.IsCancellationRequested)
                {
                    throw;
                }

                throw new AiException(T("AiTimeout"));
            }

            var output = (await outputTask).Trim();
            var error = (await errorTask).Trim();

            // transformers 即使成功也會把警告寫到 stderr，因此以結束代碼判斷成敗
            if (proc.ExitCode != 0)
            {
                throw new AiException(string.Format(T("AiTransformersErrorFmt"), LastLines(error, 6)));
            }

            onDelta?.Invoke(output);
            return output;
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            throw new AiException(string.Format(T("AiTransformersStartFailedFmt"), ex.Message), ex);
        }
        finally
        {
            try { File.Delete(tempPath); } catch { /* ignore */ }
        }
    }

    private static string LastLines(string text, int count) =>
        string.Join("\n", text.Split('\n', StringSplitOptions.RemoveEmptyEntries).TakeLast(count));

    // ==================== 測試連線 ====================

    /// <summary>測試設定是否可用。Ollama 只檢查服務與模型是否存在 (不載入模型)，其他服務實際送一則短訊息</summary>
    public static async Task<(bool Ok, string Message)> TestConnectionAsync(AppSettings settings, CancellationToken ct)
    {
        var target = ResolveTarget(settings);
        try
        {
            if (target.Kind == AiKind.Ollama)
            {
                if (string.IsNullOrWhiteSpace(target.Endpoint))
                {
                    return (false, string.Format(T("AiNoEndpointFmt"), target.DisplayName));
                }

                var models = await OllamaManager.ListModelsAsync(target.Endpoint, ct);
                if (string.IsNullOrWhiteSpace(target.Model))
                {
                    return (false, string.Format(T("AiNoModelFmt"), target.DisplayName));
                }

                var found = models.Any(m => string.Equals(m.Name, target.Model, StringComparison.OrdinalIgnoreCase)
                                            || string.Equals(m.Name, target.Model + ":latest", StringComparison.OrdinalIgnoreCase));
                return found
                    ? (true, string.Format(T("AiTestOllamaOkFmt"), target.Model, models.Count))
                    : (false, string.Format(T("AiTestOllamaNoModelFmt"), target.Model, models.Count == 0 ? "-" : string.Join(", ", models.Take(5).Select(m => m.Name))));
            }

            var reply = await ChatAsync(target, new[] { new ChatTurn("user", "Reply with the single word: OK") }, null, null, ct);
            var snippet = reply.Length > 40 ? reply[..40] + "…" : reply;
            return (true, string.Format(T("AiTestOkFmt"), target.Label, snippet));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (AiException ex)
        {
            return (false, ex.Message);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    // ==================== HTTP 共用 ====================

    private static JsonDocument ParseJson(string text)
    {
        try
        {
            return JsonDocument.Parse(text);
        }
        catch (JsonException ex)
        {
            throw new AiException("Invalid response from AI service", ex);
        }
    }

    private static StringContent JsonBody(object payload) =>
        new(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

    private static async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, AiTarget t, CancellationToken ct)
    {
        using var headerCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        headerCts.CancelAfter(HeaderTimeout);
        try
        {
            return await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, headerCts.Token);
        }
        catch (HttpRequestException ex)
        {
            throw new AiException(string.Format(T("AiConnectFailedFmt"), t.DisplayName, t.Endpoint, ex.InnerException?.Message ?? ex.Message), ex);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new AiException(T("AiTimeout"));
        }
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, AiTarget t, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var body = await response.Content.ReadAsStringAsync(ct);
        // 先遮蔽再截斷：金鑰剛好跨過截斷位置時，截斷後就比對不到、會露出前半段
        var detail = MaskKey(TryReadError(body) ?? body, t.ApiKey);
        if (detail.Length > 300)
        {
            detail = detail[..300];
        }

        var status = (int)response.StatusCode;

        throw new AiException(status switch
        {
            401 or 403 => string.Format(T("AiAuthFailedFmt"), t.DisplayName, status, detail),
            404 when t.Kind == AiKind.Ollama => string.Format(T("AiModelNotInstalledFmt"), t.Model),
            429 => string.Format(T("AiRateLimitFmt"), t.DisplayName, detail),
            _ => string.Format(T("AiHttpErrorFmt"), t.DisplayName, status, detail)
        });
    }

    /// <summary>從錯誤回應中取出訊息 (支援 {"error":"..."}、{"error":{"message":"..."}}、{"message":"..."})</summary>
    private static string? TryReadError(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            if (doc.RootElement.TryGetProperty("error", out var error))
            {
                return ErrorText(error);
            }

            if (doc.RootElement.TryGetProperty("message", out var message))
            {
                return message.ToString();
            }
        }
        catch (JsonException)
        {
            // 不是 JSON，使用原文
        }

        return null;
    }

    private static string ErrorText(JsonElement error)
    {
        if (error.ValueKind == JsonValueKind.String)
        {
            return error.GetString() ?? string.Empty;
        }

        if (error.ValueKind == JsonValueKind.Object && error.TryGetProperty("message", out var message))
        {
            return message.ValueKind == JsonValueKind.String ? message.GetString()! : error.ToString();
        }

        return error.ToString();
    }

    /// <summary>逐行讀取 Server-Sent Events，回傳 (event 名稱, data 內容)</summary>
    private static async IAsyncEnumerable<(string Event, string Data)> ReadSseAsync(Stream stream, [EnumeratorCancellation] CancellationToken ct)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8);
        var currentEvent = string.Empty;
        string? line;
        while ((line = await reader.ReadLineAsync(ct)) != null)
        {
            if (line.Length == 0)
            {
                currentEvent = string.Empty;
            }
            else if (line.StartsWith("event:", StringComparison.Ordinal))
            {
                currentEvent = line[6..].Trim();
            }
            else if (line.StartsWith("data:", StringComparison.Ordinal))
            {
                yield return (currentEvent, line[5..].Trim());
            }
        }
    }
}
