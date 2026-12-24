using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace B3.Services;

/// <summary>
/// 統一日誌服務 - 寫入資料夾內的 logs/ezcs.log (只存在本機，不會上傳)，讓正式版發生的錯誤也有紀錄可查
/// 檔案超過上限時改名為 ezcs.old.log 重新開始，最多保留兩個檔案
/// </summary>
public static class LoggerService
{
    private const long MaxBytes = 1_000_000;

    private static readonly object Gate = new();

    /// <summary>服務端的錯誤訊息可能帶有金鑰，寫入前遮蔽</summary>
    private static readonly Regex Secrets = new(@"\b(sk-|bearer\s+|(?:api[_-]?)?key=)[^\s""'&,}]+", RegexOptions.IgnoreCase);

    /// <summary>記錄檔所在資料夾</summary>
    public static string LogDirectory => Path.Combine(AppPaths.DataDirectory, "logs");

    /// <summary>目前的記錄檔</summary>
    public static string LogPath => Path.Combine(LogDirectory, "ezcs.log");

    /// <summary>記錄訊息</summary>
    public static void Log(string message) => Write("INFO", message);

    /// <summary>記錄錯誤</summary>
    public static void LogError(string message, Exception? ex = null) =>
        Write("ERROR", ex == null ? message : $"{message}{Environment.NewLine}{ex}");

    /// <summary>記錄警告</summary>
    public static void LogWarning(string message) => Write("WARN", message);

    /// <summary>記錄調試訊息 (僅偵錯版，不寫入檔案)</summary>
    [Conditional("DEBUG")]
    public static void LogDebug(string message) => Debug.WriteLine($"[DEBUG] {DateTime.Now:HH:mm:ss} - {message}");

    private static void Write(string level, string message)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {Secrets.Replace(message, "$1***")}{Environment.NewLine}";
        Debug.Write(line);
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(LogDirectory);
                var file = new FileInfo(LogPath);
                if (file.Exists && file.Length > MaxBytes)
                {
                    file.MoveTo(Path.Combine(LogDirectory, "ezcs.old.log"), overwrite: true);
                }

                // 允許同時開啟：可能有另一個執行個體，或使用者正在檢視
                using var stream = new FileStream(LogPath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
                stream.Write(Encoding.UTF8.GetBytes(line));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 無法寫入記錄檔不可影響程式運作
        }
    }
}
