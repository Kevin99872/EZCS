using System.Text.Json;
using B3.Models;
using B3.Services;

namespace B3.Tests;

/// <summary>只在 Linux / macOS 執行 (檔案權限)，Windows 上以明確理由略過</summary>
public sealed class UnixFactAttribute : FactAttribute
{
    public UnixFactAttribute()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip = "Windows 沒有 Unix 檔案權限";
        }
    }
}

/// <summary>設定檔讀寫測試：每個測試使用自己的暫存資料夾，不碰使用者的 settings.json</summary>
public sealed class ServicesSettingsTests : IDisposable
{
    private const string FakeKey = "sk-test-0123456789abcdef";

    private readonly string _dir = Path.Combine(TestEnvironment.DataDir, "settings-" + Guid.NewGuid().ToString("N"));
    private readonly LocalSettingsService _service;

    public ServicesSettingsTests()
    {
        Directory.CreateDirectory(_dir);
        _service = new LocalSettingsService(Path.Combine(_dir, "settings.json"));
    }

    private string BackupPath => _service.SettingsPath + ".bak";

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch { /* 清理失敗不影響結果 */ }
    }

    [Fact]
    public void DefaultPath_HonorsDataDirOverride()
    {
        // 只檢查路徑，不做任何讀寫：萬一失敗也不會動到真正的設定檔
        Assert.Equal(Path.Combine(TestEnvironment.DataDir, "settings.json"), new LocalSettingsService().SettingsPath);
    }

    [Fact]
    public void MissingFile_ReturnsDefaults_AndSaveCreatesFolder()
    {
        var service = new LocalSettingsService(Path.Combine(_dir, "還沒建立", "a b", "settings.json"));
        Assert.Equal(20, service.Load().QuestionsPerExam);

        service.Save(new AppSettings { QuestionsPerExam = 7 });
        Assert.Equal(7, service.Load().QuestionsPerExam);
    }

    [Fact]
    public void RoundTrip_PreservesEveryField()
    {
        var settings = new AppSettings
        {
            AiProvider = "custom:abc",
            OpenAiApiKey = FakeKey,
            PythonPath = "C:\\工具 \"x\"\\python.exe",
            FontSize = 18,
            ShuffleQuestions = false,
            CustomAiProviders = { new CustomAiProvider { Id = "abc", Name = "測試 😀", Endpoint = "http://localhost:1/v1", ApiKey = FakeKey, Model = "m" } }
        };
        settings.SyntaxColors.Keyword = "#123456";

        _service.Save(settings);

        Assert.Equal(JsonSerializer.Serialize(settings), JsonSerializer.Serialize(_service.Load()));
        Assert.Equal(new[] { "settings.json" }, Directory.GetFiles(_dir).Select(Path.GetFileName));
    }

    [Fact]
    public void ApiKeys_AreNotStoredAsPlainText_OnWindows()
    {
        _service.Save(new AppSettings
        {
            OpenAiApiKey = FakeKey, ClaudeApiKey = FakeKey + "-c", CustomAiProviders = { new CustomAiProvider { ApiKey = FakeKey + "-x" } }
        });

        Assert.Equal(!OperatingSystem.IsWindows(), File.ReadAllText(_service.SettingsPath).Contains(FakeKey));
        var loaded = _service.Load();
        Assert.Equal((FakeKey, FakeKey + "-c", FakeKey + "-x"), (loaded.OpenAiApiKey, loaded.ClaudeApiKey, loaded.CustomAiProviders[0].ApiKey));
    }

    [Fact]
    public void PlainTextKeysFromOlderVersions_StillWork_AndAreEncryptedOnLoad()
    {
        File.WriteAllText(_service.SettingsPath, JsonSerializer.Serialize(new AppSettings
        {
            FontSize = 17, OpenAiApiKey = FakeKey, CustomAiProviders = { new CustomAiProvider { Id = "a", ApiKey = FakeKey } }
        }));

        for (var i = 0; i < 2; i++)
        {
            var settings = _service.Load();
            Assert.Equal((17, FakeKey, FakeKey), (settings.FontSize, settings.OpenAiApiKey, settings.CustomAiProviders[0].ApiKey));
            Assert.Equal(!OperatingSystem.IsWindows(), File.ReadAllText(_service.SettingsPath).Contains(FakeKey));
        }

        Assert.False(File.Exists(BackupPath));
    }

    [Theory]
    [InlineData("dpapi:AAAA")]
    [InlineData("dpapi:不是 base64")]
    public void UnreadableKey_IsTreatedAsEmpty_AndKeepsOtherSettings(string stored)
    {
        // 從其他電腦或帳號複製過來的設定檔
        var text = $"{{\"OpenAiApiKey\": \"{stored}\", \"FontSize\": 21}}";
        File.WriteAllText(_service.SettingsPath, text);
        var settings = _service.Load();
        Assert.Equal((string.Empty, 21), (settings.OpenAiApiKey, settings.FontSize));
        Assert.Equal(text, File.ReadAllText(_service.SettingsPath)); // 只是讀取，不可改掉原檔
    }

    [Fact]
    public void PartialFile_KeepsKnownValues_AndDefaultsTheRest()
    {
        File.WriteAllText(_service.SettingsPath, "{\"FontSize\": 22, \"未知欄位\": [1,2], \"QuestionsPerExam\": 5}");
        var settings = _service.Load();
        Assert.Equal(22, settings.FontSize);
        Assert.Equal(5, settings.QuestionsPerExam);
        Assert.Equal("Ollama", settings.AiProvider);
        Assert.NotNull(settings.SyntaxColors);
    }

    [Fact]
    public void NullValues_FallBackToDefaults()
    {
        File.WriteAllText(_service.SettingsPath,
            "{\"PythonPath\": null, \"FontFamily\": null, \"SyntaxColors\": null, \"CustomAiProviders\": [null, {\"Id\":\"a\",\"Name\":\"n\"}], \"FontSize\": 20}");
        var settings = _service.Load();
        Assert.Equal("python", settings.PythonPath);
        Assert.NotNull(settings.FontFamily);
        Assert.NotNull(settings.SyntaxColors);
        Assert.Equal("a", Assert.Single(settings.CustomAiProviders).Id);
        Assert.Equal(20, settings.FontSize);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{\"FontSize\": ")]
    [InlineData("{\"FontSize\": \"很大\"}")]
    [InlineData("\0\0\0\0")]
    public void CorruptedFile_ReturnsDefaults(string content)
    {
        File.WriteAllText(_service.SettingsPath, content);
        Assert.Equal(14, _service.Load().FontSize);
    }

    [Fact]
    public void CorruptedFile_IsBackedUpBeforeBeingOverwritten()
    {
        var corrupted = "{\"OpenAiApiKey\": \"" + FakeKey + "\", \"FontSize\": ";
        File.WriteAllText(_service.SettingsPath, corrupted);

        // 畫面的實際流程：讀到預設值、改一個欄位、存檔
        var settings = _service.Load();
        settings.FontSize = 16;
        _service.Save(settings);
        _service.Save(settings);

        Assert.Equal(16, _service.Load().FontSize);
        Assert.Equal(corrupted, File.ReadAllText(BackupPath));
    }

    [Fact]
    public void ValidOrEmptyFile_DoesNotCreateBackup()
    {
        // 備份含有 API Key 明文，正常存檔不可多留一份
        _service.Save(new AppSettings { OpenAiApiKey = FakeKey });
        _service.Save(new AppSettings());
        File.WriteAllText(_service.SettingsPath, string.Empty);
        _service.Save(new AppSettings());
        Assert.Equal(new[] { "settings.json" }, Directory.GetFiles(_dir).Select(Path.GetFileName));
    }

    [Fact]
    public void TemporarilyLockedFile_IsRetried_InsteadOfReturningDefaults()
    {
        // 防毒或另一個執行個體短暫佔用時若回傳預設值，下一次存檔就會把 API Key 等設定全部清掉
        _service.Save(new AppSettings { OpenAiApiKey = FakeKey });
        var locked = new FileStream(_service.SettingsPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        // 用專屬執行緒：其他測試佔滿執行緒池時，Task 可能拖過重試時間才釋放
        var release = new Thread(() =>
        {
            Thread.Sleep(80);
            locked.Dispose();
        });
        release.Start();

        var settings = _service.Load();
        release.Join();
        Assert.Equal(FakeKey, settings.OpenAiApiKey);
    }

    [Fact]
    public void FailedSave_KeepsOriginal_AndLeavesNoTempCopyOfTheKey()
    {
        _service.Save(new AppSettings { FontSize = 15 });
        using (new FileStream(_service.SettingsPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            if (!OperatingSystem.IsWindows())
            {
                return; // Unix 允許取代開啟中的檔案，不會失敗
            }

            Assert.ThrowsAny<Exception>(() => _service.Save(new AppSettings { OpenAiApiKey = FakeKey }));
        }

        Assert.Equal(15, _service.Load().FontSize);
        Assert.Equal(new[] { "settings.json" }, Directory.GetFiles(_dir).Select(Path.GetFileName));
    }

    [Fact]
    public void ConcurrentSavesAndLoads_NeverCorruptTheFile()
    {
        _service.Save(new AppSettings { OpenAiApiKey = FakeKey });
        Parallel.For(0, 200, i =>
        {
            // 每個頁面各自持有一個服務實例
            var service = new LocalSettingsService(_service.SettingsPath);
            if (i % 2 == 0)
            {
                service.Save(new AppSettings { OpenAiApiKey = FakeKey, FontSize = 10 + i % 10, FontFamily = new string('字', i * 20) });
            }
            else
            {
                Assert.Equal(FakeKey, service.Load().OpenAiApiKey);
            }
        });

        Assert.Equal(FakeKey, _service.Load().OpenAiApiKey);
        Assert.Equal(new[] { "settings.json" }, Directory.GetFiles(_dir).Select(Path.GetFileName));
    }

    [UnixFact]
    public void Unix_SettingsAndBackup_AreOwnerOnly()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        const UnixFileMode ownerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        File.WriteAllText(_service.SettingsPath, "{ 舊版留下的損壞檔");
        File.SetUnixFileMode(_service.SettingsPath, ownerOnly | UnixFileMode.GroupRead | UnixFileMode.OtherRead);

        _service.Load();
        Assert.Equal(ownerOnly, File.GetUnixFileMode(_service.SettingsPath));

        _service.Save(new AppSettings());
        Assert.Equal(ownerOnly, File.GetUnixFileMode(_service.SettingsPath));
        Assert.Equal(ownerOnly, File.GetUnixFileMode(BackupPath));
    }
}
