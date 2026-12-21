using System;
using System.IO;

namespace B3.Services;

/// <summary>
/// 應用程式資料夾位置 - 資料庫放在哪裡
/// 安裝後的程式所在目錄通常是唯讀的 (Windows 的 Program Files、Linux 的 /opt、macOS 的 .app)，
/// 因此資料庫必須放在使用者資料夾；升級或重新安裝都不會動到使用者的作答紀錄
///   Windows: %LOCALAPPDATA%\B3ExamSystem\data
///   Linux:   ~/.local/share/B3ExamSystem/data
///   macOS:   ~/.local/share/B3ExamSystem/data
/// (資料夾名稱沿用舊版的 B3ExamSystem，避免更名後使用者的作答紀錄找不到)
/// 開發時 (往上找得到 B3.csproj) 維持舊行為：使用專案內的 data 資料夾
/// 環境變數 B3_DATA_DIR 可強制指定位置 (測試用，避免動到真正的使用者資料)
/// 連結: ExamDbContext / ExamCatalogDbContext
/// </summary>
public static class AppPaths
{
    public const string AppFolderName = "B3ExamSystem";

    /// <summary>資料庫所在資料夾</summary>
    public static string DataDirectory { get; } = Resolve();

    /// <summary>使用者資料夾下的資料庫資料夾</summary>
    public static string UserDataDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppFolderName, "data");

    private static string Resolve()
    {
        var overridePath = Environment.GetEnvironmentVariable("B3_DATA_DIR");
        if (!string.IsNullOrWhiteSpace(overridePath))
        {
            return overridePath;
        }

        if (!IsSourceTree())
        {
            return UserDataDirectory;
        }

        // 開發模式：沿用舊行為，往上找 data 資料夾，找不到就放在執行檔旁
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 6 && current != null; i++)
        {
            var dataDir = Path.Combine(current.FullName, "data");
            if (Directory.Exists(dataDir))
            {
                return dataDir;
            }

            current = current.Parent;
        }

        return AppContext.BaseDirectory;
    }

    /// <summary>目前是否從原始碼資料夾執行 (往上找得到 B3.csproj)</summary>
    private static bool IsSourceTree()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 6 && current != null; i++)
        {
            if (File.Exists(Path.Combine(current.FullName, "B3.csproj")))
            {
                return true;
            }

            current = current.Parent;
        }

        return false;
    }
}
