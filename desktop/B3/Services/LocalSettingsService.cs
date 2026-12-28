using B3.Models;
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;

namespace B3.Services;

/// <summary>
/// 本機設定儲存服務
/// </summary>
public class LocalSettingsService
{
    private const UnixFileMode OwnerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    private static readonly object FileLock = new();

    /// <summary>設定檔路徑</summary>
    public string SettingsPath { get; }

    public LocalSettingsService() : this(Path.Combine(AppPaths.SettingsDirectory, "settings.json"))
    {
    }

    /// <summary>可指定設定檔位置 (測試用)</summary>
    public LocalSettingsService(string settingsPath)
    {
        SettingsPath = settingsPath;
    }

    /// <summary>讀取本機設定</summary>
    public AppSettings Load()
    {
        try
        {
            lock (FileLock)
            {
                if (!File.Exists(SettingsPath))
                {
                    return new AppSettings();
                }

                RestrictToOwner(SettingsPath);
                var text = ReadText();
                var settings = FillMissing(JsonSerializer.Deserialize<AppSettings>(text, SecretProtector.JsonOptions));
                EncryptStoredKeys(settings, text);
                return settings;
            }
        }
        catch (Exception ex)
        {
            // 設定檔損壞時先用預設值，讓程式能啟動；原檔會在下次存檔時保留為 settings.json.bak
            LoggerService.LogError("載入設定檔案失敗，已恢復預設值", ex);
            return new AppSettings();
        }
    }

    /// <summary>舊版以明文存放的 API Key 立即改寫成加密內容，不必等使用者下次存檔</summary>
    private void EncryptStoredKeys(AppSettings settings, string text)
    {
        if (!SecretProtector.IsSupported)
        {
            return;
        }

        var keys = settings.CustomAiProviders.Select(provider => provider.ApiKey)
            .Append(settings.OpenAiApiKey).Append(settings.ClaudeApiKey)
            .Count(key => !string.IsNullOrEmpty(key));
        if (keys <= text.Split('"' + SecretProtector.Prefix).Length - 1)
        {
            return;
        }

        try
        {
            Save(settings);
        }
        catch (Exception ex)
        {
            // 設定檔唯讀等情況：不影響使用，下次存檔時再加密
            LoggerService.LogWarning($"無法加密設定檔中的 API Key: {ex.Message}");
        }
    }

    /// <summary>儲存本機設定</summary>
    public void Save(AppSettings settings)
    {
        var directory = Path.GetDirectoryName(SettingsPath);
        if (string.IsNullOrWhiteSpace(directory))
        {
            return;
        }

        if (!Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(settings, SecretProtector.JsonOptions);

        // 先寫暫存檔再取代，避免寫到一半當機或同時寫入造成設定檔損壞
        lock (FileLock)
        {
            var tempPath = SettingsPath + ".tmp";
            try
            {
                WriteOwnerOnly(tempPath, json);
                if (File.Exists(SettingsPath))
                {
                    RestrictToOwner(SettingsPath);
                    File.Replace(tempPath, SettingsPath, IsCorrupted() ? SettingsPath + ".bak" : null);
                }
                else
                {
                    File.Move(tempPath, SettingsPath);
                }
            }
            catch
            {
                // 暫存檔含有 API Key (Linux / macOS 為明文)，存檔失敗時不可留下
                try { File.Delete(tempPath); } catch { /* ignore */ }
                throw;
            }
        }
    }

    /// <summary>讀取設定檔；被防毒軟體或另一個執行個體短暫佔用時稍候重試，否則會誤用預設值並在下次存檔時蓋掉原設定</summary>
    private string ReadText()
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                return File.ReadAllText(SettingsPath);
            }
            catch (IOException) when (attempt < 5)
            {
                Thread.Sleep(50);
            }
        }
    }

    /// <summary>現有設定檔是否有內容但無法解析 (取代前需要備份)</summary>
    private bool IsCorrupted()
    {
        var text = ReadText();
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        try
        {
            JsonSerializer.Deserialize<AppSettings>(text);
            return false;
        }
        catch (JsonException)
        {
            return true;
        }
    }

    /// <summary>檔案中明確寫成 null 的欄位改回預設值 (各頁面都假設這些欄位不是 null)</summary>
    private static AppSettings FillMissing(AppSettings? settings)
    {
        var defaults = new AppSettings();
        if (settings == null)
        {
            return defaults;
        }

        foreach (var property in typeof(AppSettings).GetProperties())
        {
            if (property.GetValue(settings) == null)
            {
                property.SetValue(settings, property.GetValue(defaults));
            }
        }

        settings.CustomAiProviders.RemoveAll(provider => provider == null);
        return settings;
    }

    /// <summary>寫入新檔；Linux / macOS 建立時就限制為只有擁有者可讀寫 (內容含 API Key)</summary>
    private static void WriteOwnerOnly(string path, string text)
    {
        File.Delete(path);
        var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = OwnerOnly;
        }

        using var writer = new StreamWriter(path, options);
        writer.Write(text);
    }

    /// <summary>舊版建立的設定檔可能允許其他使用者讀取，Linux / macOS 上收緊為只有擁有者可讀寫</summary>
    private static void RestrictToOwner(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        try
        {
            if (File.GetUnixFileMode(path) != OwnerOnly)
            {
                File.SetUnixFileMode(path, OwnerOnly);
            }
        }
        catch
        {
            // 檔案系統不支援權限時不影響讀寫設定
        }
    }
}
