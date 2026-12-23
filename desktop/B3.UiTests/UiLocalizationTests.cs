using System.Reflection;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using B3.Localization;
using B3.Models;
using B3.ViewModels;

namespace B3.UiTests;

/// <summary>字串表完整性，以及英文介面不得出現寫死的中文</summary>
public class UiLocalizationTests
{
    private static readonly Regex Cjk = new(@"[\u3400-\u9fff]");

    private static Dictionary<string, (string Zh, string En)> Table() =>
        (Dictionary<string, (string Zh, string En)>)typeof(LocalizationService)
            .GetField("Strings", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;

    private static IEnumerable<string> Sources(params string[] patterns)
    {
        var root = Path.Combine(UiTestEnvironment.RepoRoot(), "desktop", "B3");
        return patterns.SelectMany(p => Directory.EnumerateFiles(root, p, SearchOption.AllDirectories))
            .Where(f => !Regex.IsMatch(f, @"[\\/](bin|obj)[\\/]"));
    }

    [Fact]
    public void Every_key_used_in_the_source_exists()
    {
        var keys = Table().Keys.ToHashSet();
        var used = Sources("*.axaml", "*.cs").SelectMany(file => Regex.Matches(File.ReadAllText(file),
                    @"\{loc:Loc (?<k>\w+)\}|ConverterParameter=(?<k>\w+)|\bT\(""(?<k>\w+)""\)|\bT\(\w+(\.\w+)* \? ""(?<k>\w+)"" : ""(?<k2>\w+)""\)")
                .SelectMany(m => new[] { m.Groups["k"].Value, m.Groups["k2"].Value })
                .Where(k => k.Length > 0 && k != "Key") // Key 是說明註解中的示範
                .Select(k => (Key: k, File: Path.GetFileName(file))))
            .Distinct().ToList();

        Assert.True(used.Count > 250, $"只找到 {used.Count} 個鍵值，比對規則可能已失效");
        var missing = used.Where(u => !keys.Contains(u.Key)).Select(u => $"{u.Key} ({u.File})").ToList();
        Assert.True(missing.Count == 0, "字串表缺少: " + string.Join(", ", missing));
    }

    [Fact]
    public void Both_languages_have_text_with_the_same_placeholders()
    {
        static string Holes(string s) => string.Join(",", Regex.Matches(s, @"\{(\d+)").Select(m => m.Groups[1].Value).Distinct().Order());
        var bad = Table().Where(p => string.IsNullOrWhiteSpace(p.Value.Zh) || string.IsNullOrWhiteSpace(p.Value.En)
                                     || Holes(p.Value.Zh) != Holes(p.Value.En) || Cjk.IsMatch(p.Value.En))
            .Select(p => p.Key).ToList();
        Assert.True(bad.Count == 0, string.Join(", ", bad));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task English_ui_shows_no_chinese(bool withProblems) => UiHost.Run(async () =>
    {
        UiHost.ApplySettings(s => s.UiLanguage = LocalizationService.EnUs);
        if (withProblems)
        {
            UiHost.AddProblem("P1");
            UiHost.AddProblem("P2");
        }

        var found = new List<string>();
        foreach (var page in UiPages.All.Where(p => withProblems || !UiPages.NeedsProblems(p)))
        {
            var (window, vm) = UiHost.OpenMainWindow();
            await UiPages.GoTo(window, vm, page);
            found.AddRange(VisibleTexts(window).Where(t => Cjk.IsMatch(t)
                    && t != "繁體中文"                      // 語言選單以各語言自己的名稱顯示
                    && !t.StartsWith("由匯入的題庫「")       // 存在 catalog.db 的說明 (ExamCategoryRepository 寫入)，不是介面文字
                    && !t.StartsWith("題目代碼不可為空")    // ProblemImportService 的驗證訊息，目前只有中文
                    && !t.StartsWith("Cannot reach Hugging Face: ")) // 後半段是作業系統語言的錯誤訊息
                .Select(t => $"{page}: {t}"));
            UiHost.Close(window, vm);
        }

        Assert.True(found.Count == 0, string.Join("\n", found.Distinct()));
    });

    [PythonFact]
    public Task English_ui_shows_no_chinese_after_running_and_judging() => UiHost.Run(async () =>
    {
        UiHost.ApplySettings(s => s.UiLanguage = LocalizationService.EnUs);
        UiHost.AddProblem("P1", expected: "2");
        UiHost.AddProblem("P2", expected: "2");
        var (window, vm) = UiHost.OpenMainWindow();

        await UiPages.GoTo(window, vm, "question");
        var list = Assert.IsType<ProblemListViewModel>(vm.CurrentView);
        await list.CompileAsync();
        Assert.DoesNotMatch(Cjk, list.EditorStatusText + list.CompilerOutput);
        list.Workspace.SourceCode = "pass";
        await list.CompileAsync();
        Assert.DoesNotMatch(Cjk, list.EditorStatusText + list.CompilerOutput);
        list.Workspace.SourceCode = " ";
        await list.CompileAsync();
        Assert.DoesNotMatch(Cjk, list.EditorStatusText + list.CompilerOutput);

        await UiPages.GoTo(window, vm, "exam");
        var exam = Assert.IsType<ExamViewModel>(vm.CurrentView);
        exam.UserCode = "print(input())";
        await exam.SubmitAnswerAsync();
        await UiHost.Settle();
        Assert.DoesNotMatch(Cjk, exam.LastSubmissionStatusText + exam.LastSubmissionDetailText + exam.ExamSubmissions[0].OutputResult);
        Assert.DoesNotContain(VisibleTexts(window), t => Cjk.IsMatch(t) && !t.StartsWith("由匯入的題庫「"));
        UiHost.Close(window, vm);
    });

    [Fact]
    public Task Switching_language_on_the_settings_page_updates_visible_text() => UiHost.Run(async () =>
    {
        var (window, vm) = UiHost.OpenMainWindow();
        await UiPages.GoTo(window, vm, "settings-exam");
        var settings = Assert.IsType<SettingsViewModel>(vm.CurrentView);
        Assert.Contains("中等", VisibleTexts(window));

        settings.SelectedUiLanguage = settings.LanguageOptions.Single(o => o.Code == LocalizationService.EnUs);
        await UiHost.Settle();

        var texts = VisibleTexts(window).ToList();
        Assert.Contains("Medium", texts);
        Assert.Contains("Home", texts);
        Assert.DoesNotContain(texts, t => Cjk.IsMatch(t));
        Assert.Equal("exam", settings.SelectedSection?.Key);
        // 顯示文字換了，儲存的值不變
        Assert.Equal("中等", settings.Difficulty);
        Assert.Equal(LocalizationService.EnUs, new Services.LocalSettingsService().Load().UiLanguage);
        UiHost.Close(window, vm);
    });

    /// <summary>畫面上看得到的文字 (含輸入框提示)</summary>
    private static IEnumerable<string> VisibleTexts(Window window) =>
        window.Descendants<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text ?? string.Empty)
            .Concat(window.Descendants<TextBox>().Where(t => t.IsEffectivelyVisible).SelectMany(t => new[] { t.PlaceholderText ?? string.Empty, t.Text ?? string.Empty }))
            .Where(t => t.Length > 0);
}
