using B3.Localization;
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace B3.Services;

/// <summary>
/// Windows 的 C++ 編譯器 (MinGW-w64 GCC) 安裝器 - 直接下載 WinLibs 官方釋出的 zip，驗證 SHA-256 後解壓縮
/// 不依賴 winget：winget 安裝 portable zip 需要符號連結與 PATH 更新，失敗時看不出原因也沒有進度
/// 安裝位置: %LOCALAPPDATA%\B3ExamSystem\toolchains\winlibs\mingw64\bin\g++.exe
/// 更新編譯器版本時，PinnedUrl 與 PinnedSha256 要一起改 (雜湊值可由 winget show --id BrechtSanders.WinLibs.POSIX.UCRT 取得)
/// 連結: RuntimeInstallerService.ConfigureAsync
/// </summary>
public static class WinLibsInstaller
{
    public const string PinnedUrl = "https://github.com/brechtsanders/winlibs_mingw/releases/download/16.2.0posix-23.1.3-14.0.0-ucrt-r3/winlibs-x86_64-posix-seh-gcc-16.2.0-mingw-w64ucrt-14.0.0-r3.zip";

    public const string PinnedSha256 = "3c69305081e4a647144339a936244fcf7d3d9e558319e1ad7be2cd2886d4b6a1";

    /// <summary>解壓縮後需要的磁碟空間 (約 1.6 GB) 加上下載的 zip (約 0.3 GB) 的保守估計</summary>
    private const long RequiredFreeBytes = 2_500_000_000;

    /// <summary>連線或單次讀取多久沒有資料就視為停滯</summary>
    private static readonly TimeSpan StallTimeout = TimeSpan.FromSeconds(60);

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        client.DefaultRequestHeaders.UserAgent.ParseAdd(AppInfo.UserAgent);
        return client;
    }

    private static string T(string key) => LocalizationService.T(key);

    /// <summary>編譯器安裝目錄</summary>
    public static string ToolchainDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "B3ExamSystem", "toolchains", "winlibs");

    /// <summary>已安裝的 g++.exe 路徑，沒有則回傳 null</summary>
    public static string? FindGpp()
    {
        var path = Path.Combine(ToolchainDir, "mingw64", "bin", "g++.exe");
        return File.Exists(path) ? path : null;
    }

    /// <summary>下載並安裝到預設位置</summary>
    public static Task InstallAsync(IProgress<string>? progress, CancellationToken ct) =>
        InstallFromAsync(PinnedUrl, PinnedSha256, ToolchainDir, progress, ct);

    /// <summary>
    /// 從指定網址下載 zip、驗證雜湊、解壓縮到目標目錄 (先解壓到暫存目錄，成功後才換上，失敗不會破壞既有安裝)
    /// 失敗丟出 InvalidOperationException (訊息可直接顯示)；使用者取消丟出 OperationCanceledException
    /// </summary>
    public static async Task InstallFromAsync(string url, string expectedSha256, string targetDir, IProgress<string>? progress, CancellationToken ct)
    {
        // 只允許 HTTPS 下載 (雜湊驗證為第二道防線)
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException(string.Format(T("GccDownloadFailedFmt"), "HTTPS required"));
        }

        var parent = Path.GetDirectoryName(targetDir) ?? targetDir;
        Directory.CreateDirectory(parent);

        var free = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(parent))!).AvailableFreeSpace;
        if (free < RequiredFreeBytes)
        {
            throw new InvalidOperationException(string.Format(T("GccNoSpaceFmt"), $"{RequiredFreeBytes / 1e9:0.0}", $"{free / 1e9:0.0}"));
        }

        var zipPath = Path.Combine(Path.GetTempPath(), $"b3_winlibs_{Guid.NewGuid():N}.zip");
        var staging = targetDir + ".tmp-" + Guid.NewGuid().ToString("N")[..8];
        string? backup = null;
        try
        {
            await DownloadAsync(url, expectedSha256, zipPath, progress, ct);
            await Task.Run(() => Extract(zipPath, staging, progress, ct), ct);

            // 換上新版本；舊版本若正在被使用 (g++ 執行中) 刪除會失敗，此時保留原狀並回報
            // 先把舊版本改名備份，新版本就位後才刪除；就位失敗時還原，避免留下半毀的安裝
            if (Directory.Exists(targetDir))
            {
                backup = targetDir + ".old-" + Guid.NewGuid().ToString("N")[..8];
                Directory.Move(targetDir, backup);
            }

            try
            {
                Directory.Move(staging, targetDir);
            }
            catch
            {
                if (backup != null && !Directory.Exists(targetDir) && Directory.Exists(backup))
                {
                    Directory.Move(backup, targetDir);
                    backup = null;
                }

                throw;
            }
        }
        finally
        {
            TryDelete(zipPath);
            TryDeleteDirectory(staging);
            if (backup != null)
            {
                TryDeleteDirectory(backup);
            }
        }
    }

    private static async Task DownloadAsync(string url, string expectedSha256, string zipPath, IProgress<string>? progress, CancellationToken ct)
    {
        progress?.Report(T("GccConnecting"));
        HttpResponseMessage response;
        try
        {
            using var connectCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            connectCts.CancelAfter(StallTimeout);
            response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, connectCts.Token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new InvalidOperationException(string.Format(T("GccDownloadFailedFmt"), "timeout"));
        }
        catch (HttpRequestException ex)
        {
            throw new InvalidOperationException(string.Format(T("GccDownloadFailedFmt"), ex.InnerException?.Message ?? ex.Message), ex);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(string.Format(T("GccDownloadFailedFmt"), $"HTTP {(int)response.StatusCode}"));
            }

            var total = response.Content.Headers.ContentLength ?? 0;
            await using var source = await response.Content.ReadAsStreamAsync(ct);
            await using var file = new FileStream(zipPath, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16, useAsync: true);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

            var buffer = new byte[1 << 17];
            long done = 0;
            var clock = Stopwatch.StartNew();
            long lastReport = -1000;
            long lastBytes = 0;
            double speed = 0;
            int read;
            while (true)
            {
                // 每次讀取都有停滯逾時，連線中斷但未關閉時不會永遠卡住
                try
                {
                    using var readCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    readCts.CancelAfter(StallTimeout);
                    read = await source.ReadAsync(buffer, readCts.Token);
                }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                {
                    throw new InvalidOperationException(string.Format(T("GccDownloadFailedFmt"), "timeout"));
                }
                catch (IOException ex)
                {
                    throw new InvalidOperationException(string.Format(T("GccDownloadFailedFmt"), ex.InnerException?.Message ?? ex.Message), ex);
                }

                if (read <= 0)
                {
                    break;
                }

                hash.AppendData(buffer, 0, read);
                await file.WriteAsync(buffer.AsMemory(0, read), ct);
                done += read;

                if (clock.ElapsedMilliseconds - lastReport >= 500)
                {
                    var seconds = Math.Max(0.001, (clock.ElapsedMilliseconds - Math.Max(lastReport, 0)) / 1000.0);
                    speed = lastReport < 0 ? 0 : (done - lastBytes) / seconds;
                    lastReport = clock.ElapsedMilliseconds;
                    lastBytes = done;
                    progress?.Report(string.Format(T("GccDownloadingFmt"),
                        total > 0 ? $"{done * 100.0 / total:0}" : "?", Size(done), total > 0 ? Size(total) : "?", speed > 0 ? Size((long)speed) : "…"));
                }
            }

            await file.FlushAsync(ct);

            progress?.Report(T("GccVerifyingHash"));
            var actual = Convert.ToHexString(hash.GetHashAndReset());
            if (!string.Equals(actual, expectedSha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(T("GccHashMismatch"));
            }
        }
    }

    private static void Extract(string zipPath, string staging, IProgress<string>? progress, CancellationToken ct)
    {
        Directory.CreateDirectory(staging);
        var root = Path.GetFullPath(staging) + Path.DirectorySeparatorChar;

        using var zip = ZipFile.OpenRead(zipPath);
        var entries = zip.Entries.ToList();
        var count = 0;
        foreach (var entry in entries)
        {
            ct.ThrowIfCancellationRequested();

            // 防止壓縮檔內含 ../ 路徑跳出目標目錄
            var destination = Path.GetFullPath(Path.Combine(staging, entry.FullName));
            if (!destination.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(T("GccBadArchive"));
            }

            if (entry.FullName.EndsWith('/') || entry.FullName.EndsWith('\\'))
            {
                Directory.CreateDirectory(destination);
            }
            else
            {
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                entry.ExtractToFile(destination, true);
            }

            if (++count % 200 == 0)
            {
                progress?.Report(string.Format(T("GccExtractingFmt"), count * 100 / entries.Count));
            }
        }

        progress?.Report(string.Format(T("GccExtractingFmt"), 100));
    }

    private static string Size(long bytes) =>
        bytes >= 1L << 30 ? $"{bytes / (double)(1L << 30):0.0} GB" : $"{bytes / (double)(1L << 20):0} MB";

    private static void TryDelete(string path)
    {
        try { File.Delete(path); } catch { /* 暫存檔，刪不掉不影響結果 */ }
    }

    private static void TryDeleteDirectory(string path)
    {
        try { if (Directory.Exists(path)) Directory.Delete(path, true); } catch { /* 暫存目錄，下次安裝前會用新的名稱 */ }
    }
}
