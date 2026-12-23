using B3.Localization;
using B3.Models;
using B3.Services;
using B3.ViewModels;

namespace B3.UiTests;

/// <summary>設定頁與樣式頁的儲存、重新載入與還原預設</summary>
public class ViewModelSettingsTests
{
    private static AppSettings Load() => new LocalSettingsService().Load();

    [Fact]
    public Task Saved_values_are_there_after_reopening_the_page() => UiHost.Run(() =>
    {
        var vm = new SettingsViewModel
        {
            OllamaModel = "test-model", PythonPath = "C:/py/python.exe", DefaultLanguage = "Java",
            QuestionsPerExam = 30, Difficulty = "困難", EnableSyntaxHighlighting = false
        };
        vm.AddCustomProviderCommand.Execute(null);
        vm.SelectedCustomProvider!.Name = "Mine";
        vm.SelectedCustomProvider.Endpoint = "http://127.0.0.1:9/v1";
        vm.SyntaxColorItems[0].Color = Avalonia.Media.Colors.Red;
        vm.SaveSettings();

        var again = new SettingsViewModel();
        Assert.Equal(("test-model", "C:/py/python.exe", "Java"), (again.OllamaModel, again.PythonPath, again.DefaultLanguage));
        Assert.Equal((30, "困難", false), (again.QuestionsPerExam, again.Difficulty, again.EnableSyntaxHighlighting));
        Assert.True(again.IsCustomProvider);
        Assert.Equal("Mine", again.SelectedCustomProvider?.Name);
        Assert.Equal("#FF0000", again.SyntaxColorItems[0].Hex);

        again.RemoveCustomProviderCommand.Execute(null);
        again.SaveSettings();
        Assert.Equal("Ollama", Load().AiProvider);
        Assert.Empty(Load().CustomAiProviders);
        return Task.CompletedTask;
    });

    [Fact]
    public Task Opening_pages_does_not_change_the_settings_file() => UiHost.Run(async () =>
    {
        UiHost.ApplySettings(s => { s.Difficulty = "困難"; s.QuestionsPerExam = 10; s.DefaultLanguage = "Go"; });
        var before = File.ReadAllText(UiTestEnvironment.SettingsFile);
        foreach (var page in UiPages.All.Where(p => !UiPages.NeedsProblems(p)))
        {
            var (window, vm) = UiHost.OpenMainWindow();
            await UiPages.GoTo(window, vm, page);
            UiHost.Close(window, vm);
            Assert.True(before == File.ReadAllText(UiTestEnvironment.SettingsFile), "只是開啟頁面就改動了設定: " + page);
        }
    });

    [Fact]
    public Task Style_and_settings_pages_do_not_overwrite_each_other() => UiHost.Run(() =>
    {
        var settings = new SettingsViewModel();
        using (var style = new StyleViewModel())
        {
            style.FontSize = 18;
            style.SelectedTheme = style.Themes.Single(t => t.Key == "light");
        }

        settings.OllamaModel = "m1";
        settings.SaveSettings();
        Assert.Equal((18, "light", "m1"), (Load().FontSize, Load().ThemeName, Load().OllamaModel));

        using var style2 = new StyleViewModel();
        style2.RestoreDefaultsCommand.Execute(null);
        Assert.Equal((14, "m1"), (Load().FontSize, Load().OllamaModel));
        return Task.CompletedTask;
    });

    [Fact]
    public Task Restore_defaults_applies_immediately_and_autosave_still_works_afterwards() => UiHost.Run(() =>
    {
        UiHost.ApplySettings(s => { s.UiLanguage = LocalizationService.EnUs; s.QuestionsPerExam = 40; });
        var vm = new SettingsViewModel();
        vm.ResetSettings();

        Assert.Equal(new AppSettings().QuestionsPerExam, Load().QuestionsPerExam);
        Assert.Equal(LocalizationService.ZhTw, LocalizationService.Instance.CurrentLanguage);
        Assert.Equal(LocalizationService.T("SectionGeneral"), vm.Sections[0].Title);

        vm.QuestionsPerExam = 10;
        Assert.Equal(10, Load().QuestionsPerExam);
        return Task.CompletedTask;
    });

    [PythonFact]
    public Task Runtime_setup_finishing_later_keeps_changes_made_on_other_pages() => UiHost.Run(async () =>
    {
        var old = new SettingsViewModel { PythonPath = "python" };

        // 使用者按下自動配置後離開設定頁，到其他頁面改了模型與語言
        var current = new SettingsViewModel { OllamaModel = "picked-later" };
        current.SaveSettings();
        await old.AutoConfigureRuntime("Python");

        Assert.False(old.IsRuntimeSetupRunning);
        Assert.Equal("picked-later", Load().OllamaModel);
        Assert.NotEmpty(Load().PythonPath);
    });
}
