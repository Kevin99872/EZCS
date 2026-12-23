using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using B3.Models;
using B3.Services;

namespace B3.Tests;

/// <summary>
/// 本機假 AI 伺服器：直接寫 TCP，才能重現「回應寫到一半就斷線」等 HttpListener 做不到的情況
/// </summary>
internal sealed class FakeAiServer : IDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _stop = new();

    public FakeAiServer(Func<NetworkStream, CancellationToken, Task> respond)
    {
        _listener.Start();
        Endpoint = $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}";
        _ = Task.Run(async () =>
        {
            while (!_stop.IsCancellationRequested)
            {
                using var client = await _listener.AcceptTcpClientAsync(_stop.Token);
                var stream = client.GetStream();
                await ReadRequestAsync(stream);
                try { await respond(stream, _stop.Token); } catch { /* 用戶端已斷線 */ }
            }
        });
    }

    public string Endpoint { get; }
    public string Head { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;

    /// <summary>固定內容的完整回應</summary>
    public static FakeAiServer Reply(int status, string contentType, string body) => new((s, ct) =>
        s.WriteAsync(Encoding.UTF8.GetBytes(
            $"HTTP/1.1 {status} X\r\nContent-Type: {contentType}\r\nContent-Length: {Encoding.UTF8.GetByteCount(body)}\r\nConnection: close\r\n\r\n{body}"), ct).AsTask());

    /// <summary>宣告 chunked 但沒有送出結尾區塊就斷線</summary>
    public static FakeAiServer Truncated(string contentType, string body) => new((s, ct) =>
        s.WriteAsync(Encoding.UTF8.GetBytes(
            $"HTTP/1.1 200 OK\r\nContent-Type: {contentType}\r\nTransfer-Encoding: chunked\r\n\r\n{Encoding.UTF8.GetByteCount(body):x}\r\n{body}\r\n"), ct).AsTask());

    private async Task ReadRequestAsync(NetworkStream stream)
    {
        var bytes = new List<byte>();
        var one = new byte[1];
        while (!Encoding.Latin1.GetString(bytes.ToArray()).EndsWith("\r\n\r\n") && await stream.ReadAsync(one) == 1)
        {
            bytes.Add(one[0]);
        }

        Head = Encoding.Latin1.GetString(bytes.ToArray());
        var length = Head.Split("\r\n").FirstOrDefault(l => l.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase));
        var body = new byte[length == null ? 0 : int.Parse(length["Content-Length:".Length..])];
        await stream.ReadExactlyAsync(body);
        Body = Encoding.UTF8.GetString(body);
    }

    public void Dispose()
    {
        _stop.Cancel();
        _listener.Stop();
    }
}

public sealed class ServicesAiTests
{
    private const string FakeKey = "sk-test-0123456789abcdef";
    private const string Sse = "text/event-stream";
    private static readonly ChatTurn[] Hello = { new("user", "你好") };

    private static AiTarget OpenAi(string endpoint, string key = FakeKey) =>
        new(AiKind.OpenAiCompatible, "OpenAI", "OpenAI", endpoint, key, "m", false);

    private static AiTarget Claude(string endpoint, string key = FakeKey) =>
        new(AiKind.Claude, "Claude", "Claude", endpoint, key, "claude-x", true);

    private static AiTarget Ollama(string endpoint) =>
        new(AiKind.Ollama, "Ollama", "Ollama", endpoint, string.Empty, "llama3", false);

    private static Task<string> Chat(AiTarget t, Action<string>? onDelta = null, CancellationToken ct = default) =>
        AiChatService.ChatAsync(t, Hello, "系統", onDelta, ct).WaitAsync(TimeSpan.FromSeconds(20), CancellationToken.None);

    private static string OpenAiChunk(string text) =>
        "data: " + JsonSerializer.Serialize(new { choices = new[] { new { delta = new { content = text } } } }) + "\n\n";

    // ==================== 請求內容 ====================

    [Fact]
    public async Task OpenAi_Request_HasBearerKeyModelAndSystemMessage()
    {
        using var server = FakeAiServer.Reply(200, Sse, OpenAiChunk("你") + OpenAiChunk("好") + "data: [DONE]\n\n");
        var deltas = new List<string>();
        Assert.Equal("你好", await Chat(OpenAi(server.Endpoint), deltas.Add));
        Assert.Equal(new[] { "你", "你好" }, deltas);

        Assert.StartsWith("POST /chat/completions ", server.Head);
        Assert.Contains("Authorization: Bearer " + FakeKey, server.Head);
        using var body = JsonDocument.Parse(server.Body);
        Assert.Equal("m", body.RootElement.GetProperty("model").GetString());
        Assert.True(body.RootElement.GetProperty("stream").GetBoolean());
        Assert.Equal("system", body.RootElement.GetProperty("messages")[0].GetProperty("role").GetString());
        Assert.DoesNotContain(FakeKey, server.Body);
    }

    [Fact]
    public async Task Claude_Request_UsesHeadersAndMergesHistory()
    {
        using var server = FakeAiServer.Reply(200, Sse,
            "event: message_start\ndata: {\"type\":\"message_start\"}\n\n" +
            "event: content_block_delta\ndata: {\"type\":\"content_block_delta\",\"delta\":{\"type\":\"thinking_delta\",\"thinking\":\"…\"}}\n\n" +
            "event: content_block_delta\ndata: {\"type\":\"content_block_delta\",\"delta\":{\"type\":\"text_delta\",\"text\":\"OK\"}}\n\n" +
            "event: message_stop\ndata: {\"type\":\"message_stop\"}\n\n");
        var history = new ChatTurn[] { new("assistant", "開場白"), new("user", "a"), new("user", " "), new("user", "b"), new("assistant", "c"), new("user", "d") };
        Assert.Equal("OK", await AiChatService.ChatAsync(Claude(server.Endpoint), history, "系統", null, default));

        Assert.StartsWith("POST /v1/messages ", server.Head);
        Assert.Contains("x-api-key: " + FakeKey, server.Head);
        Assert.Contains("anthropic-version: 2023-06-01", server.Head);
        using var body = JsonDocument.Parse(server.Body);
        Assert.Equal("系統", body.RootElement.GetProperty("system").GetString());
        Assert.Equal(new[] { "user:a\n\nb", "assistant:c", "user:d" },
            body.RootElement.GetProperty("messages").EnumerateArray().Select(m => $"{m.GetProperty("role").GetString()}:{m.GetProperty("content").GetString()}"));
    }

    [Fact]
    public async Task Ollama_Stream_ConcatenatesUntilDone()
    {
        using var server = FakeAiServer.Reply(200, "application/x-ndjson",
            "{\"message\":{\"content\":\"A\"},\"done\":false}\n\n{\"message\":{\"content\":\"B\"},\"done\":true}\n{\"message\":{\"content\":\"忽略\"}}\n");
        Assert.Equal("AB", await Chat(Ollama(server.Endpoint)));
        Assert.StartsWith("POST /api/chat ", server.Head);
    }

    [Fact]
    public async Task MissingEndpointKeyOrModel_FailsWithoutSending()
    {
        await Assert.ThrowsAsync<AiException>(() => Chat(OpenAi("")));
        await Assert.ThrowsAsync<AiException>(() => Chat(Claude("http://127.0.0.1:1", "")));
        await Assert.ThrowsAsync<AiException>(() => Chat(OpenAi("http://127.0.0.1:1") with { Model = " " }));
        await Assert.ThrowsAsync<AiException>(() => AiChatService.ChatAsync(OpenAi("http://127.0.0.1:1"), Array.Empty<ChatTurn>(), null, null, default));
    }

    [Theory]
    [InlineData("https://api.openai.com/v1/", "https://api.openai.com/v1")]
    [InlineData(" http://x/v1/chat/completions ", "http://x/v1")]
    [InlineData("http://localhost:11434/api/chat/", "http://localhost:11434")]
    [InlineData(null, "")]
    public void NormalizeEndpoint_StripsKnownSuffixes(string? input, string expected) =>
        Assert.Equal(expected, AiChatService.NormalizeEndpoint(input));

    [Fact]
    public void ResolveTarget_DeletedCustomProvider_FallsBackToOllama()
    {
        var target = AiChatService.ResolveTarget(new AppSettings { AiProvider = "custom:gone", OpenAiApiKey = FakeKey });
        Assert.Equal(AiKind.Ollama, target.Kind);
        Assert.Equal(string.Empty, target.ApiKey);
    }

    // ==================== 串流異常 ====================

    [Fact]
    public async Task NullErrorAndNullDelta_AreNotTreatedAsFailures()
    {
        // 部分 OpenAI 相容服務每個區塊都帶 "error": null，結尾區塊的 delta 為 null
        using var server = FakeAiServer.Reply(200, Sse,
            "data: {\"error\":null,\"choices\":[{\"delta\":{\"content\":\"OK\"}}]}\n\n" +
            "data: {\"error\":null,\"choices\":[{\"delta\":null,\"finish_reason\":\"stop\"}]}\n\ndata: [DONE]\n\n");
        Assert.Equal("OK", await Chat(OpenAi(server.Endpoint)));

        using var json = FakeAiServer.Reply(200, "application/json", "{\"error\":null,\"choices\":[{\"message\":{\"content\":\"OK\"}}]}");
        Assert.Equal("OK", await Chat(OpenAi(json.Endpoint)));

        using var ollama = FakeAiServer.Reply(200, "application/x-ndjson", "{\"error\":null,\"message\":{\"content\":\"OK\"}}\n{\"message\":null,\"done\":true}\n");
        Assert.Equal("OK", await Chat(Ollama(ollama.Endpoint)));
    }

    [Fact]
    public async Task CleanEndWithoutDoneMarker_ReturnsReceivedText()
    {
        // 有些相容服務不送 [DONE]，不能當成失敗
        using var server = FakeAiServer.Reply(200, Sse, OpenAiChunk("完整回答"));
        Assert.Equal("完整回答", await Chat(OpenAi(server.Endpoint)));
    }

    [Theory]
    [InlineData("openai")]
    [InlineData("claude")]
    [InlineData("ollama")]
    public async Task ConnectionDroppedMidStream_ThrowsAiException(string kind)
    {
        using var server = kind switch
        {
            "openai" => FakeAiServer.Truncated(Sse, OpenAiChunk("一半")),
            "claude" => FakeAiServer.Truncated(Sse, "data: {\"type\":\"content_block_delta\",\"delta\":{\"text\":\"一半\"}}\n\n"),
            _ => FakeAiServer.Truncated("application/x-ndjson", "{\"message\":{\"content\":\"一半\"}}\n")
        };
        var target = kind switch { "openai" => OpenAi(server.Endpoint), "claude" => Claude(server.Endpoint), _ => Ollama(server.Endpoint) };
        var received = string.Empty;
        await Assert.ThrowsAsync<AiException>(() => Chat(target, text => received = text));
        Assert.Equal("一半", received);
    }

    [Theory]
    [InlineData("data: {\"choices\":[{\"delta\":\n\n")]
    [InlineData("data: not json\n\n")]
    [InlineData("data: {\"choices\":[5]}\n\n")]
    [InlineData("data: {\"error\":{\"message\":{\"nested\":1}}}\n\n")]
    public async Task MalformedStream_ThrowsAiException(string body)
    {
        using var server = FakeAiServer.Reply(200, Sse, body);
        await Assert.ThrowsAsync<AiException>(() => Chat(OpenAi(server.Endpoint)));
    }

    [Theory]
    [InlineData("localhost:1234/v1")]
    [InlineData("沒有網址")]
    [InlineData("http://[bad")]
    public async Task InvalidEndpoint_ThrowsAiException(string endpoint) =>
        await Assert.ThrowsAsync<AiException>(() => Chat(OpenAi(endpoint)));

    // ==================== HTTP 錯誤、取消 ====================

    [Theory]
    [InlineData(400, "{\"message\":[\"a\",\"b\"]}")]
    [InlineData(401, "{\"error\":\"bad key\"}")]
    [InlineData(301, "")]
    [InlineData(404, "<html>not found</html>")]
    [InlineData(429, "{\"error\":{\"message\":\"slow down\"}}")]
    [InlineData(500, "[]")]
    public async Task HttpErrors_ThrowAiException(int status, string body)
    {
        using var server = FakeAiServer.Reply(status, "application/json", body);
        await Assert.ThrowsAsync<AiException>(() => Chat(OpenAi(server.Endpoint)));
    }

    [Fact]
    public async Task ConnectionRefused_ThrowsAiException()
    {
        string endpoint;
        using (var server = FakeAiServer.Reply(200, Sse, "")) { endpoint = server.Endpoint; }
        await Assert.ThrowsAsync<AiException>(() => Chat(OpenAi(endpoint)));
    }

    [Theory]
    [InlineData("HTTP/1.1 200 OK\r\nContent-Type: text/event-stream\r\nTransfer-Encoding: chunked\r\n\r\n")]
    [InlineData("HTTP/1.1 500 X\r\nContent-Type: application/json\r\nContent-Length: 100\r\n\r\n{")]
    [InlineData("")]
    public async Task Cancel_StopsWaitingAtEveryStage(string partialResponse)
    {
        using var server = new FakeAiServer(async (s, ct) =>
        {
            await s.WriteAsync(Encoding.ASCII.GetBytes(partialResponse), ct);
            await Task.Delay(Timeout.Infinite, ct);
        });
        using var cts = new CancellationTokenSource(300);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Chat(OpenAi(server.Endpoint), null, cts.Token));
    }

    // ==================== 金鑰不外洩 ====================

    [Theory]
    [InlineData(401, "application/json", "{\"error\":{\"message\":\"Incorrect API key provided: " + FakeKey + "\"}}")]
    [InlineData(500, "text/plain", "Authorization: Bearer " + FakeKey)]
    [InlineData(200, Sse, "data: {\"error\":{\"message\":\"bad key " + FakeKey + "\"}}\n\n")]
    [InlineData(200, "application/json", "{\"error\":\"bad key " + FakeKey + "\"}")]
    public async Task KeyEchoedByServer_IsMasked(int status, string contentType, string body)
    {
        using var server = FakeAiServer.Reply(status, contentType, body);
        var ex = await Assert.ThrowsAsync<AiException>(() => Chat(OpenAi(server.Endpoint)));
        Assert.DoesNotContain(FakeKey, ex.ToString());
        Assert.Contains("***", ex.Message);
    }

    [Fact]
    public async Task KeyAcrossTruncationBoundary_IsNotPartiallyLeaked()
    {
        using var server = FakeAiServer.Reply(401, "text/plain", new string('x', 285) + FakeKey);
        var ex = await Assert.ThrowsAsync<AiException>(() => Chat(OpenAi(server.Endpoint)));
        Assert.DoesNotContain(FakeKey[..10], ex.Message);
    }

    [Theory]
    [InlineData("sk-test-0123456789\r\nX-Injected: 1")]
    [InlineData("sk-測試金鑰0123456789")]
    public async Task KeyInvalidAsHeader_ThrowsAiException_WithoutLeakingIt(string key)
    {
        using var server = FakeAiServer.Reply(200, Sse, OpenAiChunk("x"));
        foreach (var target in new[] { OpenAi(server.Endpoint, key), Claude(server.Endpoint, key) })
        {
            var ex = await Assert.ThrowsAsync<AiException>(() => Chat(target));
            Assert.DoesNotContain("0123456789", ex.ToString());
        }
    }

    [Fact]
    public void TargetToString_DoesNotContainKey() =>
        Assert.DoesNotContain(FakeKey, OpenAi("http://x").ToString());

    // ==================== Ollama 管理 ====================

    [Theory]
    [InlineData("{\"models\":null}", 0)]
    [InlineData("{}", 0)]
    [InlineData("{\"models\":[{\"name\":\"a:latest\",\"size\":null,\"details\":null},{\"name\":\"b\",\"size\":5}]}", 2)]
    public async Task OllamaModels_ToleratesNulls(string body, int count)
    {
        using var server = FakeAiServer.Reply(200, "application/json", body);
        Assert.Equal(count, (await OllamaManager.ListModelsAsync(server.Endpoint, default)).Count);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("{\"models\":")]
    public async Task OllamaModels_UnexpectedResponse_ThrowsAiException(string body)
    {
        using var server = FakeAiServer.Reply(200, "application/json", body);
        await Assert.ThrowsAsync<AiException>(() => OllamaManager.ListModelsAsync(server.Endpoint, default));
    }

    [Fact]
    public async Task OllamaVersion_InvalidEndpoint_ReturnsNull()
    {
        Assert.Null(await OllamaManager.GetVersionAsync("localhost:11434x", default));
        using var server = FakeAiServer.Reply(200, "application/json", "[]");
        Assert.Null(await OllamaManager.GetVersionAsync(server.Endpoint, default));
    }

    [Fact]
    public async Task OllamaPull_ReportsProgress_AndFailsWhenIncomplete()
    {
        using (var ok = FakeAiServer.Reply(200, "application/x-ndjson", "{\"status\":\"pulling\",\"total\":10,\"completed\":4}\n{\"status\":\"success\"}\n"))
        {
            await OllamaManager.PullAsync(ok.Endpoint, "m", null, default);
            Assert.Contains("\"model\":\"m\"", ok.Body);
        }

        foreach (var body in new[] { "{\"status\":\"pulling\"}\n", "{\"error\":\"no space\"}\n", "{\"status\":\n", "" })
        {
            using var server = FakeAiServer.Reply(200, "application/x-ndjson", body);
            await Assert.ThrowsAsync<AiException>(() => OllamaManager.PullAsync(server.Endpoint, "m", null, default));
        }

        using var dropped = FakeAiServer.Truncated("application/x-ndjson", "{\"status\":\"pulling\"}\n");
        await Assert.ThrowsAsync<AiException>(() => OllamaManager.PullAsync(dropped.Endpoint, "m", null, default));
    }

    // ==================== Hugging Face / 主題 ====================

    [Fact]
    public void ParseQuants_MergesShards_AndIgnoresNonModels()
    {
        var quants = HuggingFaceService.ParseQuants(new (string, long)[]
        {
            ("m-Q4_K_M.gguf", 10), ("Q8_0/m-00001-of-00002.gguf", 20), ("Q8_0/m-00002-of-00002.gguf", 5),
            ("mmproj-f16.gguf", 1), ("README.md", 1), ("m.gguf", 1), (".gguf", 1)
        });
        Assert.Equal(new[] { new HfQuant("Q4_K_M", 10, 1), new HfQuant("Q8_0", 25, 2) }, quants);
    }

    [Theory]
    [InlineData("藍色", "dark")]
    [InlineData("淺色", "light")]
    [InlineData("ocean", "ocean")]
    [InlineData("不存在", "dark")]
    [InlineData(null, "dark")]
    public void ThemeKey_IsNormalized(string? name, string expected) => Assert.Equal(expected, ThemeService.NormalizeKey(name));

    [Fact]
    public void ThemePalettes_HaveUniqueKeys_AndParsableColors()
    {
        Assert.Equal(ThemeService.All.Count, ThemeService.All.Select(p => p.Key).Distinct().Count());
        foreach (var palette in ThemeService.All)
        {
            foreach (var property in typeof(ThemePalette).GetProperties().Where(p => p.PropertyType == typeof(string)))
            {
                var value = (string)property.GetValue(palette)!;
                if (value.StartsWith('#'))
                {
                    Assert.True(Avalonia.Media.Color.TryParse(value, out _), $"{palette.Key}.{property.Name}");
                }
            }
        }
    }
}
