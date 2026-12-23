using System.Net;
using System.Text;
using Avalonia.Threading;
using B3.Models;
using B3.ViewModels;
using B3.Views;

namespace B3.UiTests;

/// <summary>列舉程式的每一個頁面，並負責從主視窗導覽過去</summary>
internal static class UiPages
{
    public static readonly string[] SettingsSections = { "general", "exam", "editor", "key", "data", "ai", "about" };

    /// <summary>所有頁面名稱 (AI 聊天室在考試結算頁右側)</summary>
    public static readonly string[] All = new[]
        {
            "home", "bank", "bank-expanded", "import", "import-sheet", "question", "exam-setup", "exam", "exam-result", "ai-chat",
            "review", "localai", "style"
        }
        .Concat(SettingsSections.Select(s => "settings-" + s)).ToArray();

    /// <summary>需要題庫有題目才進得去的頁面</summary>
    public static bool NeedsProblems(string page) => page is "bank-expanded" or "exam-setup" or "exam" or "exam-result" or "ai-chat";

    public static async Task GoTo(MainWindow window, MainWindowViewModel vm, string page)
    {
        switch (page)
        {
            case "home":
                vm.NavigateToPage("home");
                await UiHost.Settle(150);
                break;
            case "bank":
            case "bank-expanded":
                vm.NavigateToPage("bank");
                var bank = Assert.IsType<BankViewModel>(vm.CurrentView);
                await UiHost.WaitFor(() => bank.StatusMessage.Length > 0, "題庫載入");
                if (page == "bank-expanded")
                {
                    bank.OfficialBanks[0].IsExpanded = true;
                    await UiHost.Settle(300);
                }
                break;
            case "import":
            case "import-sheet":
                vm.NavigateToPage("import");
                await UiHost.Settle();
                if (page == "import-sheet")
                {
                    var import = Assert.IsType<ImportViewModel>(vm.CurrentView);
                    window.Descendants<Avalonia.Controls.TabControl>().Single().SelectedIndex = 1;
                    import.AddSpreadsheetRow();
                }
                break;
            case "question":
                vm.NavigateToPage("question");
                var list = Assert.IsType<ProblemListViewModel>(vm.CurrentView);
                await UiHost.WaitFor(() => !list.IsLoading, "題目載入");
                if (list.Problems.Count > 0)
                {
                    list.SelectedProblem = list.Problems[0];
                }
                break;
            case "exam-setup":
            case "exam":
            case "exam-result":
            case "ai-chat":
                await GoToExam(vm, page);
                break;
            case "review":
                vm.ShowReview();
                await ((ReviewViewModel)vm.CurrentView).LoadPendingReviewsAsync();
                break;
            case "localai":
                vm.NavigateToPage("localai");
                var llm = Assert.IsType<LocalLlmViewModel>(vm.CurrentView);
                await UiHost.WaitFor(() => !llm.IsChecking && !llm.IsSearching, "偵測 Ollama");
                break;
            case "style":
                vm.NavigateToPage("style");
                break;
            default:
                vm.OpenSettings();
                var settings = Assert.IsType<SettingsViewModel>(vm.CurrentView);
                settings.SelectedSection = settings.Sections.Single(s => "settings-" + s.Key == page);
                break;
        }

        await UiHost.Settle(150);
    }

    private static async Task GoToExam(MainWindowViewModel vm, string page)
    {
        vm.NavigateToPage("home");
        var home = Assert.IsType<HomeViewModel>(vm.CurrentView);
        await UiHost.WaitFor(() => home.SelectedCard != null, "首頁卡片");
        await vm.StartExamFromCardAsync(home.SelectedCard!);
        var exam = Assert.IsType<ExamViewModel>(vm.CurrentView);
        if (page == "exam-setup")
        {
            return;
        }

        await exam.StartExamAsync(60, home.SelectedCard!.ExamType, 2);
        Assert.True(exam.IsExamActive);
        if (page == "exam")
        {
            return;
        }

        exam.ExamSubmissions.Add(new UserSubmission
        {
            Problem = exam.CurrentProblem!, ProblemId = exam.CurrentProblem!.ProblemId, UserCode = "print(input())",
            IsCorrect = false, OutputResult = "Input: 1\nExpected: 2\nActual: 1\nResult: WA", SubmittedAt = DateTime.Now
        });
        exam.EndExam();
        var result = Assert.IsType<ExamResultViewModel>(vm.CurrentView);
        if (page == "ai-chat")
        {
            result.Chat.Messages.Add(new ChatMessageItem(ChatRole.User, result.Chat.QuickPrompts[0]));
            result.Chat.Messages.Add(new ChatMessageItem(ChatRole.Assistant, "## Hint\n- **Read** the input\n```python\nn = int(input())\nprint(n * 2)\n```\nDone."));
            result.Chat.Messages.Add(new ChatMessageItem(ChatRole.Assistant, "HTTP 500") { IsError = true });
        }
    }
}
