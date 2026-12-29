using System.Runtime.CompilerServices;
using B3.Services;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace B3.UiTests;

/// <summary>在任何程式碼碰到使用者資料之前，把資料庫與設定檔都導到暫存資料夾，並擋掉對外連線</summary>
internal static class UiTestEnvironment
{
    public static string DataDir { get; private set; } = string.Empty;

    public static string SettingsFile => Path.Combine(DataDir, "settings.json");

    public static string LayoutFile => Path.Combine(DataDir, "layout.json");

    [ModuleInitializer]
    internal static void Init()
    {
        DataDir = Path.Combine(Path.GetTempPath(), "B3UiTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(DataDir);
        Environment.SetEnvironmentVariable("B3_DATA_DIR", DataDir);

        // 對外的 HTTP(S) 一律導到不存在的代理 (立即失敗)，只放行本機的假服務
        Environment.SetEnvironmentVariable("HTTP_PROXY", "http://127.0.0.1:9");
        Environment.SetEnvironmentVariable("HTTPS_PROXY", "http://127.0.0.1:9");
        Environment.SetEnvironmentVariable("NO_PROXY", "127.0.0.1,localhost");

        AssertIsolated();

        AppDomain.CurrentDomain.ProcessExit += (_, _) =>
        {
            try { Directory.Delete(DataDir, true); } catch { /* 清理失敗不影響結果 */ }
        };
    }

    /// <summary>確認資料庫與設定檔都指向暫存資料夾；沒有隔離就直接中止，絕不讓測試碰到真正的設定檔 (內含 API Key)</summary>
    public static void AssertIsolated()
    {
        var actual = new LocalSettingsService().SettingsPath;
        if (!string.Equals(Path.GetFullPath(actual), Path.GetFullPath(SettingsFile), StringComparison.OrdinalIgnoreCase)
            || !AppPaths.DataDirectory.StartsWith(DataDir, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"測試資料未隔離，中止以免動到真實資料: {actual} / {AppPaths.DataDirectory}");
        }
    }

    public static string RepoRoot()
    {
        // 建置輸出可能在 repo 之外 (--artifacts-path)，因此以原始碼位置往上找
        var dir = new DirectoryInfo(Path.GetDirectoryName(SourcePath())!);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "EZCS-Original-Python-problem-list")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("找不到 repo 根目錄");
    }

    private static string SourcePath([CallerFilePath] string path = "") => path;
}
