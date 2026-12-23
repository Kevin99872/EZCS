using System.Runtime.CompilerServices;

namespace B3.Tests;

/// <summary>
/// 在任何程式碼碰到 AppPaths 之前，先把 B3_DATA_DIR 指到暫存資料夾，
/// 確保測試絕不會讀寫使用者真正的資料庫。
/// AppPaths.DataDirectory 是 static 欄位、只會解析一次，因此用 ModuleInitializer 最早期設定。
/// </summary>
internal static class TestEnvironment
{
    public static string DataDir { get; private set; } = string.Empty;

    [ModuleInitializer]
    internal static void Init()
    {
        DataDir = Path.Combine(Path.GetTempPath(), "B3Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(DataDir);
        Environment.SetEnvironmentVariable("B3_DATA_DIR", DataDir);
        AppDomain.CurrentDomain.ProcessExit += (_, _) =>
        {
            try { Directory.Delete(DataDir, true); } catch { /* 清理失敗不影響結果 */ }
        };
    }

    /// <summary>由輸出目錄往上找；輸出目錄放在 repo 外時 (--artifacts-path) 改由本檔的原始碼位置往上找</summary>
    public static string RepoRoot() =>
        FindRepoRoot(AppContext.BaseDirectory) ?? FindRepoRoot(Path.GetDirectoryName(SourcePath())!)
        ?? throw new DirectoryNotFoundException("找不到 repo 根目錄");

    private static string SourcePath([CallerFilePath] string path = "") => path;

    private static string? FindRepoRoot(string start)
    {
        var dir = new DirectoryInfo(start);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Skills-Contest-problem-list", "Skills-Contest-problems.csv")))
        {
            dir = dir.Parent;
        }
        return dir?.FullName;
    }
}

/// <summary>所有會碰資料庫的測試放同一個 collection，序列執行避免互相干擾</summary>
[CollectionDefinition("Database")]
public sealed class DatabaseCollection : ICollectionFixture<DatabaseFixture> { }

public sealed class DatabaseFixture
{
    public DatabaseFixture()
    {
        // 確認資料夾真的是暫存資料夾，再初始化資料庫
        if (!B3.Services.AppPaths.DataDirectory.StartsWith(Path.GetFullPath(Path.GetTempPath()), StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("測試資料夾不在暫存目錄，中止以免動到真實資料: " + B3.Services.AppPaths.DataDirectory);
        }
        B3.Data.ExamDbContext.Initialize();
        B3.Data.ExamCatalogDbContext.Initialize();
    }
}
