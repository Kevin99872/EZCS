using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using B3.Localization;
using B3.ViewModels;
using B3.Views;

namespace B3.UiTests;

/// <summary>已載入題庫頁：新增題庫按鈕、空狀態引導、刪除確認與編輯</summary>
public class UiBankPageTests
{
    private static Button ButtonWithText(MainWindow window, string key) =>
        window.Descendants<Button>().First(b => b.IsEffectivelyVisible && Equals(b.Content, LocalizationService.T(key)));

    /// <summary>以滑鼠實際點擊 (按下 + 放開)，確認按鈕沒有被其他元素蓋住</summary>
    private static async Task Click(MainWindow window, Control control)
    {
        var point = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;
        window.MouseMove(point);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        await UiHost.Settle();
    }

    [Theory]
    [InlineData("zh-TW")]
    [InlineData("en-US")]
    public Task Add_bank_opens_the_import_page(string language) => UiHost.Run(async () =>
    {
        UiHost.ApplySettings(s => s.UiLanguage = language);
        var (window, vm) = UiHost.OpenMainWindow();
        await UiPages.GoTo(window, vm, "bank");

        await Click(window, ButtonWithText(window, "AddBank"));

        Assert.IsType<ImportViewModel>(vm.CurrentView);
        Assert.Single(window.Descendants<ImportView>());
        Assert.Equal("import", vm.SelectedMainItem?.Key);
        UiHost.Close(window, vm);
    });

    [Fact]
    public Task Empty_bank_page_tells_a_new_user_to_import_a_bank() => UiHost.Run(async () =>
    {
        var (window, vm) = UiHost.OpenMainWindow();
        await UiPages.GoTo(window, vm, "bank");
        Assert.Contains(window.Descendants<TextBlock>(), t => t.IsEffectivelyVisible && t.Text?.Contains("新增題庫") == true && t.Text.Contains("CSV"));
        // 沒有卡片時不該叫使用者點卡片
        Assert.DoesNotContain(window.Descendants<TextBlock>(), t => t.IsEffectivelyVisible && t.Text == LocalizationService.T("OfficialBanksDesc"));
        UiHost.Close(window, vm);

        UiHost.AddProblem("P1");
        (window, vm) = UiHost.OpenMainWindow();
        await UiPages.GoTo(window, vm, "bank");
        Assert.DoesNotContain(window.Descendants<TextBlock>(), t => t.IsEffectivelyVisible && t.Text?.Contains("CSV") == true);
        Assert.Contains(window.Descendants<TextBlock>(), t => t.IsEffectivelyVisible && t.Text == LocalizationService.T("OfficialBanksDesc"));
        UiHost.Close(window, vm);
    });

    [Fact]
    public Task Empty_problem_page_points_to_import() => UiHost.Run(async () =>
    {
        var (window, vm) = UiHost.OpenMainWindow();
        await UiPages.GoTo(window, vm, "question");
        var list = Assert.IsType<ProblemListViewModel>(vm.CurrentView);
        Assert.Contains(window.Descendants<TextBlock>(), t => t.IsEffectivelyVisible && t.Text?.Contains("匯入") == true && t.Text.Contains("題"));
        Assert.Contains(list.SelectedExamType, list.ExamTypeOptions);
        UiHost.Close(window, vm);
    });

    [Fact]
    public Task Deleting_a_problem_needs_confirmation() => UiHost.Run(async () =>
    {
        UiHost.AddProblem("P1");
        UiHost.AddProblem("P2");
        var (window, vm) = UiHost.OpenMainWindow();
        await UiPages.GoTo(window, vm, "bank-expanded");
        var bank = Assert.IsType<BankViewModel>(vm.CurrentView);

        await Click(window, ButtonWithText(window, "Delete"));
        Assert.Equal("P1", bank.PendingDeleteProblem?.ProblemCode);
        bank.CancelDelete();
        await bank.ConfirmDeleteAsync();
        Assert.Equal(2, bank.TotalQuestionCount);

        bank.DeleteProblem(bank.OfficialBanks[0].Problems[0]);
        await Task.WhenAll(bank.ConfirmDeleteAsync(), bank.ConfirmDeleteAsync());
        await UiHost.WaitFor(() => bank.TotalQuestionCount == 1, "重新載入");
        Assert.Equal("P2", bank.OfficialBanks[0].Problems.Single().ProblemCode);
        UiHost.Close(window, vm);
    });

    [Fact]
    public Task Editing_from_the_bank_page_fills_the_import_form() => UiHost.Run(async () =>
    {
        var problem = UiHost.AddProblem("P1", cases: 2);
        var (window, vm) = UiHost.OpenMainWindow();
        await UiPages.GoTo(window, vm, "bank-expanded");

        await Click(window, ButtonWithText(window, "Edit"));

        var import = Assert.IsType<ImportViewModel>(vm.CurrentView);
        await UiHost.WaitFor(() => import.SingleTestCases.Count == 2, "載入測資");
        Assert.Equal((problem.ProblemCode, problem.Title), (import.SingleProblemCode, import.SingleTitle));
        Assert.Equal("import", vm.SelectedMainItem?.Key);
        UiHost.Close(window, vm);
    });

    [Fact]
    public Task Leaving_pages_while_they_load_logs_no_errors() => UiHost.Run(async () =>
    {
        await UiHost.ImportPythonBankAsync();
        var (window, vm) = UiHost.OpenMainWindow();
        for (var round = 0; round < 3; round++)
        {
            foreach (var key in new[] { "home", "question", "bank", "import", "localai", "style" })
            {
                vm.NavigateToPage(key);
            }

            vm.OpenSettings();
        }

        await UiHost.Settle(300);
        Assert.IsType<SettingsViewModel>(vm.CurrentView);
        vm.NavigateToPage("bank");
        await UiHost.WaitFor(() => ((BankViewModel)vm.CurrentView).TotalQuestionCount == 50, "題庫載入");
        UiHost.Close(window, vm);
    });
}
