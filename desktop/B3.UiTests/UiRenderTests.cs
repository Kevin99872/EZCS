using Avalonia.Controls;
using Avalonia.VisualTree;
using B3.Localization;

namespace B3.UiTests;

/// <summary>每一頁 × 語言 × 主題 × 視窗大小都實際繪圖；設定 B3_UI_SHOTS 時輸出 PNG 供人工檢視</summary>
public class UiRenderTests
{
    public static TheoryData<string, string, int, int, bool> Cases()
    {
        var data = new TheoryData<string, string, int, int, bool>();
        foreach (var (language, theme) in new[] { ("zh-TW", "dark"), ("zh-TW", "light"), ("en-US", "dark"), ("en-US", "light") })
        foreach (var (w, h) in new[] { (1280, 800), (900, 600) })
        foreach (var withProblems in new[] { false, true })
        {
            data.Add(language, theme, w, h, withProblems);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public Task Every_page_renders_without_errors(string language, string theme, int width, int height, bool withProblems) => UiHost.Run(async () =>
    {
        UiHost.ApplySettings(s =>
        {
            s.UiLanguage = language;
            s.ThemeName = theme;
        });
        if (withProblems)
        {
            await UiHost.ImportPythonBankAsync();
        }

        foreach (var page in UiPages.All)
        {
            if (UiPages.NeedsProblems(page) && !withProblems)
            {
                continue;
            }

            var (window, vm) = UiHost.OpenMainWindow(width, height);
            await UiPages.GoTo(window, vm, page);
            UiHost.Shot(window, $"{(withProblems ? "data" : "empty")}-{width}-{language[..2]}-{theme}-{page}");
            Assert.DoesNotContain(window.Descendants<TextBlock>(), t => t.Text?.StartsWith("Not Found:") == true || t.Text?.StartsWith("View Create Error") == true);
            UiHost.Close(window, vm);
        }

        Assert.Equal(language, LocalizationService.Instance.CurrentLanguage);
        Assert.True(UiLogSink.Instance.Entries.Count == 0, string.Join("\n", UiLogSink.Instance.Entries.Distinct().Take(40)));
    });
}
