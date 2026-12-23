using System.IO.Compression;
using System.Reflection;
using B3.Services;

namespace B3.Tests;

/// <summary>執行環境偵測 / 安裝器測試：以暫存資料夾內的假執行檔模擬版本，不下載也不安裝任何東西</summary>
public sealed class JudgeInstallerTests : IDisposable
{
    private readonly string _dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "B3Tests", "installer_" + Guid.NewGuid().ToString("N"))).FullName;

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch { }
    }

    private string FakeTool(string name, string body)
    {
        var path = Path.Combine(_dir, name + ".cmd");
        File.WriteAllText(path, "@echo off\r\n" + body + "\r\n");
        return path;
    }

    // ---- 版本太舊的執行環境不可當作可用 ----
    [Fact]
    public async Task DotNet_OldSdkOnly_IsNotAccepted()
    {
        if (!OperatingSystem.IsWindows()) return;
        var old = FakeTool("dotnet", "echo 8.0.100 [C:\\fake\\sdk]");
        Assert.NotEqual(old, await new RuntimeInstallerService().DetectAsync(RuntimeKind.DotNet, old));
    }

    [Fact]
    public async Task DotNet_Sdk10_IsAccepted()
    {
        if (!OperatingSystem.IsWindows()) return;
        var ok = FakeTool("dotnet", "echo 8.0.100 [C:\\fake\\sdk]\r\necho 10.0.100 [C:\\fake\\sdk]");
        Assert.Equal(ok, await new RuntimeInstallerService().DetectAsync(RuntimeKind.DotNet, ok));
    }

    [Fact]
    public async Task Java8_IsNotAccepted()
    {
        if (!OperatingSystem.IsWindows()) return;
        // Java 8 看不懂 --list-modules，也不支援判題用的編譯方式
        var old = FakeTool("java", "if \"%1\"==\"-version\" (\r\necho java version \"1.8.0_401\" 1>&2\r\nexit /b 0\r\n)\r\necho Unrecognized option: %1 1>&2\r\nexit /b 1");
        Assert.NotEqual(old, await new RuntimeInstallerService().DetectAsync(RuntimeKind.Java, old));
    }

    [RuntimeFact("java")]
    public async Task RealJdk_IsAccepted() =>
        Assert.NotNull(await new RuntimeInstallerService().DetectAsync(RuntimeKind.Java, "java"));

    // ---- 取消 ----
    [Fact]
    public async Task IsCommandAvailable_PropagatesCancellation()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        // 取消不可被當成「找不到套件管理員」
        var method = typeof(RuntimeInstallerService).GetMethod("IsCommandAvailableAsync", BindingFlags.NonPublic | BindingFlags.Static)!;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            (Task<bool>)method.Invoke(null, ["cmd", "/c exit 0", cts.Token])!);
    }

    // ---- WinLibs 解壓縮 ----
    private void Extract(string zipPath, string staging)
    {
        var method = typeof(WinLibsInstaller).GetMethod("Extract", BindingFlags.NonPublic | BindingFlags.Static)!;
        try { method.Invoke(null, [zipPath, staging, null, CancellationToken.None]); }
        catch (TargetInvocationException ex) { throw ex.InnerException!; }
    }

    private string Zip(params string[] entryNames)
    {
        var path = Path.Combine(_dir, "test.zip");
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        foreach (var name in entryNames)
        {
            using var w = new StreamWriter(zip.CreateEntry(name).Open());
            w.Write("x");
        }
        return path;
    }

    [Theory]
    [InlineData("../escape.txt")]
    [InlineData("a/../../escape.txt")]
    [InlineData("../staging-sibling/escape.txt")]
    public void Extract_RejectsPathTraversal(string entry)
    {
        var staging = Path.Combine(_dir, "staging");
        Assert.Throws<InvalidOperationException>(() => Extract(Zip("ok.txt", entry), staging));
        Assert.False(File.Exists(Path.Combine(_dir, "escape.txt")));
        Assert.False(Directory.Exists(Path.Combine(_dir, "staging-sibling")));
    }

    [Fact]
    public void Extract_WritesNestedFiles()
    {
        var staging = Path.Combine(_dir, "staging");
        Extract(Zip("mingw64/bin/g++.exe", "mingw64/readme.txt"), staging);
        Assert.True(File.Exists(Path.Combine(staging, "mingw64", "bin", "g++.exe")));
    }

    [Theory]
    [InlineData("http://example.invalid/a.zip")]
    [InlineData("file:///C:/a.zip")]
    [InlineData("not a url")]
    public async Task Install_RequiresHttps(string url)
    {
        var target = Path.Combine(_dir, "target");
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            WinLibsInstaller.InstallFromAsync(url, new string('0', 64), target, null, CancellationToken.None));
        Assert.False(Directory.Exists(target));
    }
}
