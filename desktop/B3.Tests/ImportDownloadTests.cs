using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using B3.Services;

namespace B3.Tests;

/// <summary>
/// 網址下載防護：以本機 listener 扮演 HTTP 代理伺服器，真正的下載流程照跑，
/// 目標網址用文件保留位址 (203.0.113.0/24)，因此不會連到外部網路。
/// </summary>
public sealed class ImportDownloadTests : IDisposable
{
    private const string Url = "http://203.0.113.5/bank.csv";
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _stop = new();
    private readonly List<string> _requests = new();
    private readonly HashSet<string> _tempBefore = TempDirs();

    public void Dispose()
    {
        _stop.Cancel();
        _listener.Stop();
    }

    private static HashSet<string> TempDirs()
    {
        var root = Path.Combine(Path.GetTempPath(), "B3Import");
        return Directory.Exists(root) ? Directory.GetDirectories(root).ToHashSet() : new HashSet<string>();
    }

    /// <summary>失敗的下載不可留下暫存資料夾 (給其他同時執行的測試一點時間清掉自己的)</summary>
    private async Task AssertNoTempLeftAsync()
    {
        var sw = Stopwatch.StartNew();
        while (TempDirs().Except(_tempBefore).Any())
        {
            Assert.True(sw.Elapsed < TimeSpan.FromSeconds(5), "下載失敗後仍留有暫存資料夾");
            await Task.Delay(50);
        }
    }

    private ProblemImportService Start(Func<string, NetworkStream, CancellationToken, Task> respond, TimeSpan? idle = null)
    {
        _listener.Start();
        _ = Task.Run(async () =>
        {
            while (!_stop.IsCancellationRequested)
            {
                var client = await _listener.AcceptTcpClientAsync(_stop.Token);
                _ = Task.Run(async () =>
                {
                    using (client)
                    {
                        try
                        {
                            var stream = client.GetStream();
                            var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, leaveOpen: true);
                            var target = (await reader.ReadLineAsync())!.Split(' ')[1];
                            while (!string.IsNullOrEmpty(await reader.ReadLineAsync())) { }
                            lock (_requests) { _requests.Add(target); }
                            await respond(target, stream, _stop.Token);
                        }
                        catch (IOException) { }
                        catch (OperationCanceledException) { }
                    }
                });
            }
        });
        var port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        return new ProblemImportService(new WebProxy($"http://127.0.0.1:{port}"), idle);
    }

    private static Task Send(NetworkStream stream, string head, string body = "") =>
        stream.WriteAsync(Encoding.UTF8.GetBytes($"HTTP/1.1 {head}\r\nConnection: close\r\n\r\n{body}")).AsTask();

    private static Task Redirect(NetworkStream stream, string location) =>
        Send(stream, $"302 Found\r\nLocation: {location}\r\nContent-Length: 0");

    [Theory]
    [InlineData("text/plain; charset=utf-8")]
    [InlineData("text/csv")]
    [InlineData("application/octet-stream")]
    public async Task Downloads_file_and_follows_relative_redirect(string contentType)
    {
        using var svc = Start((url, s, _) => url.EndsWith("/bank.csv")
            ? Redirect(s, "/real/data")
            : Send(s, $"200 OK\r\nContent-Type: {contentType}\r\nContent-Length: 7", "A,B\n1,2"));
        var path = await svc.DownloadToTempAsync(Url);
        try
        {
            Assert.EndsWith(".csv", path);
            Assert.Equal("A,B\n1,2", await File.ReadAllTextAsync(path));
            Assert.Equal(new[] { Url, "http://203.0.113.5/real/data" }, _requests);
        }
        finally { Directory.Delete(Path.GetDirectoryName(path)!, true); }
    }

    [Theory]
    [InlineData("http://127.0.0.1/bank.csv")]
    [InlineData("http://localhost/bank.csv")]
    [InlineData("http://2130706433/bank.csv")]
    [InlineData("http://0x7f.1/bank.csv")]
    [InlineData("http://[::1]/bank.csv")]
    [InlineData("http://[::ffff:10.0.0.1]/bank.csv")]
    [InlineData("http://192.168.0.1/bank.csv")]
    [InlineData("http://169.254.169.254/latest/meta-data")]
    [InlineData("//10.1.2.3/bank.csv")]
    public async Task Redirect_to_private_address_is_refused_before_connecting(string location)
    {
        using var svc = Start((_, s, _) => Redirect(s, location));
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => svc.DownloadToTempAsync(Url));
        Assert.Contains("內部網路", ex.Message);
        Assert.Equal(new[] { Url }, _requests);
    }

    [Theory]
    [InlineData("file:///C:/Windows/win.ini")]
    [InlineData("ftp://203.0.113.9/bank.csv")]
    public async Task Redirect_to_other_scheme_is_refused(string location)
    {
        using var svc = Start((_, s, _) => Redirect(s, location));
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => svc.DownloadToTempAsync(Url));
        Assert.Contains("通訊協定", ex.Message);
    }

    [Fact]
    public async Task Redirect_loop_stops()
    {
        using var svc = Start((_, s, _) => Redirect(s, Url));
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => svc.DownloadToTempAsync(Url));
        Assert.Contains("次數過多", ex.Message);
        Assert.Equal(6, _requests.Count);
    }

    [Fact]
    public async Task Declared_oversize_is_refused_without_reading_body()
    {
        using var svc = Start((_, s, _) => Send(s, "200 OK\r\nContent-Type: text/csv\r\nContent-Length: 31457281"));
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => svc.DownloadToTempAsync(Url));
        Assert.Contains("30 MB", ex.Message);
        await AssertNoTempLeftAsync();
    }

    [Fact]
    public async Task Undeclared_oversize_is_cut_off_and_cleaned_up()
    {
        using var svc = Start(async (_, s, token) =>
        {
            await Send(s, "200 OK\r\nContent-Type: text/csv");
            var block = new byte[1 << 20];
            while (true) { await s.WriteAsync(block, token); }
        });
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => svc.DownloadToTempAsync(Url));
        Assert.Contains("30 MB", ex.Message);
        await AssertNoTempLeftAsync();
    }

    [Theory]
    [InlineData("404 Not Found\r\nContent-Length: 0")]
    [InlineData("200 OK\r\nContent-Type: text/csv\r\nContent-Length: 100")]   // 內容比宣告的短
    public async Task Http_error_or_truncated_body_fails_and_cleans_up(string head)
    {
        using var svc = Start((_, s, _) => Send(s, head));
        await Assert.ThrowsAnyAsync<Exception>(() => svc.DownloadToTempAsync(Url));
        await AssertNoTempLeftAsync();
    }

    [Fact]
    public async Task Html_page_is_refused_instead_of_being_parsed_as_csv()
    {
        using var svc = Start((_, s, _) => Send(s, "200 OK\r\nContent-Type: text/html; charset=utf-8", "<html>請先登入</html>"));
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => svc.DownloadToTempAsync(Url));
        Assert.Contains("網頁", ex.Message);
        await AssertNoTempLeftAsync();
    }

    [Fact]
    public async Task Stalled_body_times_out()
    {
        using var svc = Start(async (_, s, token) =>
        {
            await Send(s, "200 OK\r\nContent-Type: text/csv\r\nContent-Length: 100", "A,B\n");
            await Task.Delay(Timeout.Infinite, token);
        }, TimeSpan.FromMilliseconds(300));
        var download = svc.DownloadToTempAsync(Url);
        Assert.Same(download, await Task.WhenAny(download, Task.Delay(TimeSpan.FromSeconds(8))));
        await Assert.ThrowsAsync<TimeoutException>(() => download);
        await AssertNoTempLeftAsync();
    }

    [Fact]
    public async Task Cancelling_mid_body_cleans_up()
    {
        using var cts = new CancellationTokenSource();
        using var svc = Start(async (_, s, token) =>
        {
            await Send(s, "200 OK\r\nContent-Type: text/csv\r\nContent-Length: 100", "A,B\n");
            await Task.Delay(200, token);
            cts.Cancel();
            await Task.Delay(Timeout.Infinite, token);
        });
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => svc.DownloadToTempAsync(Url, cts.Token));
        await AssertNoTempLeftAsync();
    }
}
