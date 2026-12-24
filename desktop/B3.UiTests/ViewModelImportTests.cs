using System.Net;
using System.Reflection;
using System.Text;
using Avalonia.Controls;
using B3.Data;
using B3.Localization;
using B3.Services;
using B3.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace B3.UiTests;

/// <summary>匯入頁流程：預覽 → 驗證 → 匯入、單題編輯、作業中離開頁面</summary>
public class ViewModelImportTests
{
    private const string Header = "ProblemCode,ExamType,Title,Description,Difficulty,Status,SolutionLanguage,SolutionCode,OrderIndex,IsExample,TestInput,ExpectedOutput\n";

    private static string Csv(params string[] rows)
    {
        var path = Path.Combine(UiTestEnvironment.DataDir, Guid.NewGuid().ToString("N") + ".csv");
        File.WriteAllText(path, Header + string.Join("\n", rows) + "\n", new UTF8Encoding(true));
        return path;
    }

    private static string Row(string code, string title = "T", int order = 1) =>
        $"{code},TEST,{title},Desc,1,Active,Python,print(1),{order},True,1,1";

    private static int ProblemCount()
    {
        using var db = new ExamDbContext();
        return db.Problems.AsNoTracking().Count();
    }

    [Fact]
    public Task Page_opens_with_instructions_not_a_reset_message() => UiHost.Run(() =>
    {
        using var vm = new ImportViewModel();
        Assert.Contains("CSV", vm.ImportStatusMessage);
        Assert.DoesNotContain("TXT", vm.SupportedFormats);
        return Task.CompletedTask;
    });

    [Fact]
    public Task Preview_validate_and_import() => UiHost.Run(async () =>
    {
        using var vm = new ImportViewModel();
        await vm.PreviewSpreadsheetAsync(Csv(Row("A1"), Row("A1", order: 2), Row("A2")));
        Assert.Equal(3, vm.PreviewRows.Count);
        Assert.All(vm.PreviewRows, r => Assert.True(r.IsValid, r.ValidationMessage));
        Assert.Equal(0, ProblemCount());

        await vm.ValidateSpreadsheetRows();
        Assert.Empty(vm.ValidationIssues);
        await vm.ImportSpreadsheetAsync();

        Assert.Equal(2, ProblemCount());
        Assert.Equal(new[] { "A1", "A2" }, vm.LoadedProblems.Select(p => p.ProblemCode).Order());
        Assert.False(vm.IsBusy);
        Assert.False(vm.IsProgressVisible);
        Assert.False(vm.CanCancelOperation);
    });

    [Fact]
    public Task English_ui_reports_import_results_and_errors_in_english() => UiHost.Run(async () =>
    {
        UiHost.ApplySettings(s => s.UiLanguage = LocalizationService.EnUs);
        using var vm = new ImportViewModel();
        void AssertEnglish(string expected)
        {
            Assert.Contains(expected, vm.ImportStatusMessage);
            // 含全形標點
            Assert.DoesNotMatch(@"[\u3000-\u9fff\uff00-\uffef]", vm.ImportStatusMessage
                + string.Concat(vm.ValidationIssues.Select(i => i.Message)) + string.Concat(vm.PreviewRows.Select(r => r.ValidationMessage)));
        }

        await vm.PreviewSpreadsheetAsync(Csv(Row("A1"), Row("A1", order: 2)));
        await vm.ImportSpreadsheetAsync();
        AssertEnglish("Imported 1 problems (1 new, 0 updated) with 2 test cases");

        // 不覆蓋時另外附上略過的題數
        vm.OverwriteExisting = false;
        await vm.PreviewSpreadsheetAsync(Csv(Row("A1"), Row("A2")));
        await vm.ImportSpreadsheetAsync();
        AssertEnglish("skipped 1 existing problems");

        // 列驗證訊息
        await vm.PreviewSpreadsheetAsync(Csv(Row("A3", title: "").Replace("Python", "Cobol").Replace("Desc", "")));
        await vm.ImportSpreadsheetAsync();
        AssertEnglish("Import stopped");
        Assert.Contains("Title is required; Description is required", Assert.Single(vm.ValidationIssues).Message);
        Assert.Contains("'Cobol'", vm.PreviewRows[0].ValidationMessage);

        // 單題表單
        await vm.ImportSingleProblemAsync();
        AssertEnglish("The form is not valid: Problem code is required; ");
        vm.SingleProblemCode = "S1";
        vm.SingleTitle = "T";
        vm.SingleDescription = "D";
        vm.SingleTestCases[0].Input = "1";
        vm.SingleTestCases[0].ExpectedOutput = "1";
        await vm.ImportSingleProblemAsync();
        AssertEnglish("Saved problem S1");

        // 檔案與網址錯誤
        await vm.PreviewSpreadsheetAsync(Csv("\"never closed"));
        AssertEnglish("a quote is never closed");
        vm.ImportUrl = "http://127.0.0.1/bank.csv";
        await vm.LoadFromUrlAsync();
        AssertEnglish("internal network addresses");
    });

    [Fact]
    public Task Invalid_rows_block_the_import_until_fixed() => UiHost.Run(async () =>
    {
        using var vm = new ImportViewModel();
        await vm.PreviewSpreadsheetAsync(Csv(Row("A1"), Row("A2", title: "")));
        await vm.ImportSpreadsheetAsync();

        Assert.Equal(0, ProblemCount());
        Assert.True(vm.ShowInvalidRowsOnly);
        var bad = Assert.Single(vm.PreviewRows);
        Assert.Contains("標題", Assert.Single(vm.ValidationIssues).Message);

        bad.Title = "Fixed";
        Assert.True(bad.IsValid);
        await vm.ImportSpreadsheetAsync();
        Assert.Equal(2, ProblemCount());
    });

    [Fact]
    public Task Single_form_keeps_blank_lines_and_indentation_of_test_data() => UiHost.Run(async () =>
    {
        using var vm = new ImportViewModel();
        vm.SingleProblemCode = "CPE042";
        vm.SingleTitle = "T";
        vm.SingleDescription = "D";
        vm.SingleSolutionCode = "print(1)";
        vm.SingleTestCases.Clear();
        vm.SingleTestCases.Add(new() { OrderIndex = 1, Input = "\r\n  a b\r\n", ExpectedOutput = "\r\n  *\r\n ***\r\n" });
        await vm.ImportSingleProblemAsync();

        using var db = new ExamDbContext();
        var saved = await db.TestCases.AsNoTracking().SingleAsync();
        Assert.Equal("\n  a b", saved.Input);
        Assert.Equal("  *\n ***", saved.ExpectedOutput);

        // 只有空白的驗證資料仍視為沒有填寫
        vm.SingleTestCases[0].ExpectedOutput = " \r\n ";
        await vm.ImportSingleProblemAsync();
        Assert.Contains(vm.ValidationIssues, issue => issue.Field == "ExpectedOutput");
        Assert.Equal("  *\n ***", (await db.TestCases.AsNoTracking().SingleAsync()).ExpectedOutput);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task Url_download_can_be_cancelled(bool byLeavingThePage) => UiHost.Run(async () =>
    {
        // 所有連線都導向本機一個不回應的代理伺服器，不會真的連到外部
        using var proxy = new ViewModelFailureTests.FakeOllama(null);
        var vm = new ImportViewModel { ImportUrl = "http://8.8.8.8/bank.csv" };
        typeof(ImportViewModel).GetField("_importService", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(vm, new ProblemImportService(new WebProxy(proxy.Endpoint)));

        var load = vm.LoadFromUrlAsync();
        await UiHost.WaitFor(() => proxy.Connected.Task.IsCompleted, "開始下載");
        var couldCancel = vm.CanCancelOperation;
        if (byLeavingThePage)
        {
            vm.Dispose();
        }
        else
        {
            vm.CancelOperation();
        }

        await UiHost.WaitFor(() => load.IsCompleted, "下載被取消", 5000);
        await load;
        Assert.True(couldCancel);
        Assert.False(vm.IsBusy);
        Assert.False(vm.CanCancelOperation);
        Assert.Equal(LocalizationService.T("ImportCancelled"), vm.ImportStatusMessage);
        vm.Dispose();
    });

    [Fact]
    public Task Double_click_on_import_runs_once() => UiHost.Run(async () =>
    {
        using var vm = new ImportViewModel();
        await vm.PreviewSpreadsheetAsync(Csv(Row("A1"), Row("A2")));
        await Task.WhenAll(vm.ImportSpreadsheetAsync(), vm.ImportSpreadsheetAsync());
        Assert.Equal(2, ProblemCount());
        Assert.False(vm.IsBusy);
    });

    [Fact]
    public Task Missing_or_unsupported_files_are_rejected_with_a_message() => UiHost.Run(async () =>
    {
        using var vm = new ImportViewModel();
        var before = vm.ImportStatusMessage;
        await vm.PreviewSpreadsheetsAsync(new[] { "Z:/nope.csv" });
        Assert.NotEqual(before, vm.ImportStatusMessage);
        await vm.ImportSpreadsheetAsync();
        vm.ImportUrl = " ";
        await vm.LoadFromUrlAsync();
        Assert.Equal(0, ProblemCount());
        Assert.False(vm.IsBusy);
    });

    [Fact]
    public Task Leaving_the_page_during_an_import_does_not_throw() => UiHost.Run(async () =>
    {
        var (window, vm) = UiHost.OpenMainWindow();
        await UiPages.GoTo(window, vm, "import");
        var import = Assert.IsType<ImportViewModel>(vm.CurrentView);
        await import.PreviewSpreadsheetAsync(Csv(Enumerable.Range(1, 1500).Select(i => Row("A" + i)).ToArray()));

        var running = import.ImportSpreadsheetAsync();
        vm.NavigateToPage("bank");
        await running;

        Assert.False(import.IsBusy);
        // 只會留下完整的題目，不會有缺測資的半成品
        using var db = new ExamDbContext();
        Assert.Equal(0, db.Problems.Count(p => p.TestCases.Count == 0));

        // 離開後可以立即重新匯入
        using var again = new ImportViewModel();
        await again.PreviewSpreadsheetAsync(Csv(Row("B1")));
        await again.ImportSpreadsheetAsync();
        Assert.True(db.Problems.Any(p => p.ProblemCode == "B1"));
        UiHost.Close(window, vm);
    });

    [Fact]
    public Task Single_problem_is_kept_in_the_form_until_it_saves() => UiHost.Run(async () =>
    {
        using var vm = new ImportViewModel();
        vm.SingleProblemCode = "S1";
        vm.SingleTestCases[0].Input = "1";
        vm.SingleTestCases[0].ExpectedOutput = "1";
        await vm.AddSingleProblem();
        Assert.Equal("S1", vm.SingleProblemCode);
        Assert.Equal(0, ProblemCount());

        vm.SingleTitle = "Title";
        vm.SingleDescription = "Desc";
        await vm.AddSingleProblem();
        Assert.Equal(string.Empty, vm.SingleProblemCode);
        Assert.Equal(1, ProblemCount());

        await vm.EditLoadedProblem(vm.LoadedProblems.Single());
        Assert.Equal("S1", vm.SingleProblemCode);
        vm.SingleTitle = "Changed";
        await vm.ImportSingleProblemAsync();
        using var db = new ExamDbContext();
        Assert.Equal("Changed", db.Problems.Single().Title);
        Assert.Equal(1, db.TestCases.Count());
    });

    [Fact]
    public Task Problem_picker_shows_no_edit_or_delete_button_when_nothing_is_selected() => UiHost.Run(async () =>
    {
        UiHost.AddProblem("P1");
        var (window, vm) = UiHost.OpenMainWindow();
        await UiPages.GoTo(window, vm, "import");
        var combo = window.Descendants<ComboBox>().First();
        Assert.DoesNotContain(combo.Descendants<Button>(), b => b.IsEffectivelyVisible);

        ((ImportViewModel)vm.CurrentView).SelectedLoadedProblem = ((ImportViewModel)vm.CurrentView).LoadedProblems[0];
        await UiHost.Settle();
        Assert.Equal(2, combo.Descendants<Button>().Count(b => b.IsEffectivelyVisible));
        UiHost.Close(window, vm);
    });
}
