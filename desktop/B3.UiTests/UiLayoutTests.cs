using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using B3.Docking;
using B3.Localization;
using B3.ViewModels;

namespace B3.UiTests;

/// <summary>視窗最小尺寸下，每個可操作的控制項都必須看得到或捲得到</summary>
public class UiLayoutTests
{
    [Theory]
    [InlineData("zh-TW", 900, 600)]
    [InlineData("en-US", 900, 600)]
    [InlineData("en-US", 1280, 800)]
    public Task Every_control_is_reachable(string language, int width, int height) => UiHost.Run(async () =>
    {
        UiHost.ApplySettings(s => s.UiLanguage = language);
        await UiHost.ImportPythonBankAsync();
        var unreachable = new List<string>();
        foreach (var page in UiPages.All)
        {
            var (window, vm) = UiHost.OpenMainWindow(width, height);
            await UiPages.GoTo(window, vm, page);
            var area = new Rect(window.Bounds.Size).Inflate(1);
            foreach (var control in window.Descendants<Control>()
                         .Where(c => c is Button or ComboBox or TextBox or ToggleSwitch && c.IsEffectivelyVisible && c.TemplatedParent == null))
            {
                var bounds = new Rect(control.Bounds.Size).TransformToAABB(control.TransformToVisual(window)!.Value);
                var scrollable = control.GetVisualAncestors().OfType<ScrollViewer>()
                    .Any(s => s.VerticalScrollBarVisibility != ScrollBarVisibility.Disabled && s.Bounds.Height > 40);
                if (!area.Contains(bounds) && !scrollable)
                {
                    unreachable.Add($"{page}: {control.GetType().Name} '{(control as ContentControl)?.Content}' {bounds}");
                }
            }

            UiHost.Close(window, vm);
        }

        Assert.True(unreachable.Count == 0, string.Join("\n", unreachable));
    });

    [Theory]
    [InlineData("zh-TW")]
    [InlineData("en-US")]
    public Task Result_page_stays_usable_at_the_minimum_window_size(string language) => UiHost.Run(async () =>
    {
        UiHost.ApplySettings(s => s.UiLanguage = language);
        UiHost.AddProblem("P1");
        UiHost.AddProblem("P2");
        var (window, vm) = UiHost.OpenMainWindow(900, 600);
        await UiPages.GoTo(window, vm, "exam-result");

        Rect Of(Visual v) => new Rect(v.Bounds.Size).TransformToAABB(v.TransformToVisual(window)!.Value);
        var home = Of(window.Descendants<Button>().Single(b => Equals(b.Content, LocalizationService.T("ReturnHome"))));
        foreach (var stat in window.Descendants<Border>().Where(b => b.Classes.Contains("stat")))
        {
            Assert.False(Of(stat).Intersects(home), $"統計方塊 {Of(stat)} 與返回首頁按鈕 {home} 重疊");
        }

        foreach (var key in new[] { "YourCode", "JudgeOutput" })
        {
            var title = window.Descendants<TextBlock>().Single(t => t.Text == LocalizationService.T(key));
            var pane = title.GetVisualAncestors().OfType<DockGroupView>().Single();
            Assert.True(pane.Bounds.Width >= 100, $"{key} 欄寬只有 {pane.Bounds.Width}");
        }

        UiHost.Close(window, vm);
    });
}
