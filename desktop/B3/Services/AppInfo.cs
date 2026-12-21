using System;
using System.Reflection;

namespace B3.Services;

/// <summary>
/// 應用程式版本資訊 - 唯一來源是 B3.csproj 的 &lt;Version&gt;，建置時寫入組件資訊
/// 連結: MainWindow (側欄版本) / SettingsViewModel (關於) / 各服務的 User-Agent / 打包腳本 (scripts/package)
/// </summary>
public static class AppInfo
{
    /// <summary>版本號，例如 2.1.0 (不含 git 修訂碼)</summary>
    public static string Version { get; } = ReadVersion();

    /// <summary>顯示用版本，例如 v2.1.0</summary>
    public static string VersionText => "v" + Version;

    /// <summary>HTTP 請求的 User-Agent</summary>
    public static string UserAgent => "EZCS/" + Version;

    private static string ReadVersion()
    {
        var assembly = typeof(AppInfo).Assembly;
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(informational))
        {
            // 新版 SDK 會在版本後面接 "+修訂碼"，只取前半
            var plus = informational.IndexOf('+');
            return plus > 0 ? informational[..plus] : informational;
        }

        var version = assembly.GetName().Version;
        return version == null ? "0.0.0" : $"{version.Major}.{version.Minor}.{version.Build}";
    }
}
