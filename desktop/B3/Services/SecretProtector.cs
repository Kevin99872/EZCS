using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace B3.Services;

/// <summary>
/// 設定檔內 API Key 的加密 - Windows 使用 DPAPI，只有同一個 Windows 帳號能解開，複製走設定檔也讀不到金鑰
/// Linux / macOS 沒有對應的系統功能，維持原樣，由檔案權限 (只有擁有者可讀寫) 保護
/// 連結: LocalSettingsService
/// </summary>
internal static class SecretProtector
{
    /// <summary>加密後內容的開頭；沒有此開頭的是舊版留下的明文，讀取時照常接受</summary>
    public const string Prefix = "dpapi:";

    public static bool IsSupported => OperatingSystem.IsWindows();

    /// <summary>讀寫設定檔用的 JSON 選項：名稱以 ApiKey 結尾的文字欄位自動加解密</summary>
    public static JsonSerializerOptions JsonOptions { get; } = new()
    {
        WriteIndented = true,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { ProtectApiKeys } }
    };

    private static void ProtectApiKeys(JsonTypeInfo type)
    {
        foreach (var property in type.Properties)
        {
            if (property.PropertyType == typeof(string) && property.Name.EndsWith("ApiKey", StringComparison.Ordinal))
            {
                property.CustomConverter = new Converter();
            }
        }
    }

    private static string Protect(string text)
    {
        if (!OperatingSystem.IsWindows() || text.Length == 0)
        {
            return text;
        }

        return Prefix + Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(text), null, DataProtectionScope.CurrentUser));
    }

    private static string Unprotect(string text)
    {
        if (!text.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return text;
        }

        try
        {
            return OperatingSystem.IsWindows()
                ? Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(text[Prefix.Length..]), null, DataProtectionScope.CurrentUser))
                : string.Empty;
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            // 設定檔來自其他電腦或其他帳號：金鑰無法還原，視為未填寫，其餘設定照常使用
            LoggerService.LogWarning("無法解開設定檔中的 API Key，請到設定頁重新輸入");
            return string.Empty;
        }
    }

    private sealed class Converter : JsonConverter<string>
    {
        public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            Unprotect(reader.GetString() ?? string.Empty);

        public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) =>
            writer.WriteStringValue(Protect(value));
    }
}
