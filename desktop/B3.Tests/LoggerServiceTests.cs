using B3.Services;

namespace B3.Tests;

/// <summary>記錄檔：內容、金鑰遮蔽與大小上限</summary>
public sealed class LoggerServiceTests
{
    private static string Read(string path)
    {
        using var reader = new StreamReader(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
        return reader.ReadToEnd();
    }

    [Fact]
    public void Errors_are_written_with_inner_exceptions_and_without_keys()
    {
        var id = Guid.NewGuid().ToString("N");
        LoggerService.LogError(id, new InvalidOperationException("外層 Bearer abc.def key=zzz111", new IOException("內層 sk-secret123 " + id)));

        var old = Path.Combine(LoggerService.LogDirectory, "ezcs.old.log");
        var text = Read(LoggerService.LogPath) + (File.Exists(old) ? Read(old) : string.Empty);
        Assert.Contains("[ERROR] " + id, text);
        Assert.Contains("內層 sk-*** " + id, text);
        Assert.DoesNotContain("secret123", text);
        Assert.DoesNotContain("abc.def", text);
        Assert.DoesNotContain("zzz111", text);
    }

    [Fact]
    public void Log_starts_over_when_it_gets_too_large()
    {
        var id = Guid.NewGuid().ToString("N");
        LoggerService.Log(id + new string('x', 1_100_000));
        LoggerService.Log("next");

        Assert.Contains(id, Read(Path.Combine(LoggerService.LogDirectory, "ezcs.old.log")));
        Assert.True(new FileInfo(LoggerService.LogPath).Length < 1_000_000);
    }
}
