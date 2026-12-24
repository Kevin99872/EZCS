using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using AvaloniaEdit;
using B3.Data;
using B3.Localization;
using B3.Models;
using B3.Services;
using B3.ViewModels;
using B3.Views;
using Microsoft.EntityFrameworkCore;

namespace B3.UiTests;

/// <summary>設定頁的資料管理與關於頁按鈕、考試設定與快捷鍵是否真的生效</summary>
public class ViewModelSettingsActionTests
{
    private static void AddSubmission(int problemId)
    {
        using var db = new ExamDbContext();
        db.UserSubmissions.Add(new UserSubmission { ProblemId = problemId, UserCode = "x", SubmittedAt = DateTime.Now });
        db.SaveChanges();
    }

    private static int Submissions()
    {
        using var db = new ExamDbContext();
        return db.UserSubmissions.Count();
    }

    [Fact]
    public Task Every_button_on_the_data_and_about_sections_has_a_command() => UiHost.Run(async () =>
    {
        foreach (var page in new[] { "settings-data", "settings-about" })
        {
            var (window, vm) = UiHost.OpenMainWindow();
            await UiPages.GoTo(window, vm, page);
            await UiHost.Settle();
            var dead = window.Descendants<SettingsView>().Single().Descendants<Button>()
                .Where(b => b.IsEffectivelyVisible && b.TemplatedParent == null && b.Command == null).Select(b => b.Content?.ToString()).ToList();
            Assert.True(dead.Count == 0, $"{page} 有沒作用的按鈕: {string.Join(", ", dead)}");
            UiHost.Close(window, vm);
        }
    });

    [Fact]
    public Task Reset_progress_asks_first_and_cancel_keeps_the_records() => UiHost.Run(async () =>
    {
        AddSubmission(UiHost.AddProblem("P1").ProblemId);
        var (window, main) = UiHost.OpenMainWindow();
        await UiPages.GoTo(window, main, "settings-data");
        var vm = (SettingsViewModel)main.CurrentView!;

        await vm.RunDataActionAsync("reset");
        Assert.True(vm.IsConfirmVisible);
        UiHost.Shot(window, "settings-confirm");
        vm.CancelConfirm();
        await vm.ConfirmAsync(); // 取消後即使再觸發確認也不可執行
        Assert.Equal(1, Submissions());

        await vm.RunDataActionAsync("reset");
        await vm.ConfirmAsync();
        Assert.False(vm.IsConfirmVisible);
        Assert.Equal(0, Submissions());
        Assert.NotEmpty(vm.DataStatus);
        UiHost.Shot(window, "settings-data-done");
        UiHost.Close(window, main);
    });

    [Fact]
    public Task Export_and_backup_write_to_the_chosen_path_and_report_errors() => UiHost.Run(async () =>
    {
        AddSubmission(UiHost.AddProblem("P1").ProblemId);
        var dir = Directory.CreateDirectory(Path.Combine(UiTestEnvironment.DataDir, "out-" + Guid.NewGuid().ToString("N"))).FullName;
        var vm = new SettingsViewModel { PickSavePath = name => Task.FromResult<string?>(Path.Combine(dir, name)) };
        await vm.RunDataActionAsync("export");
        await vm.RunDataActionAsync("backup");
        Assert.Equal(new[] { ".csv", ".db" }, Directory.GetFiles(dir).Select(Path.GetExtension).Order());

        vm.PickSavePath = _ => Task.FromResult<string?>(null); // 使用者按取消
        await vm.RunDataActionAsync("export");
        Assert.Empty(vm.DataStatus);

        vm.PickSavePath = name => Task.FromResult<string?>(Path.Combine(dir, "missing", name));
        await vm.RunDataActionAsync("export");
        Assert.NotEmpty(vm.DataStatus);
    });

    [Fact]
    public Task Restore_backup_asks_first_and_reports_the_result() => UiHost.Run(async () =>
    {
        AddSubmission(UiHost.AddProblem("P1").ProblemId);
        var backup = Path.Combine(UiTestEnvironment.DataDir, "restore-" + Guid.NewGuid().ToString("N") + ".db");
        await UserDataService.BackupDatabaseAsync(backup);
        await UserDataService.ResetProgressAsync();

        var vm = new SettingsViewModel { PickBackupFile = () => Task.FromResult<string?>(null) };
        await vm.RunDataActionAsync("restore");
        Assert.False(vm.IsConfirmVisible); // 沒有選檔案

        vm.PickBackupFile = () => Task.FromResult<string?>(backup);
        await vm.RunDataActionAsync("restore");
        Assert.True(vm.IsConfirmVisible);
        Assert.Equal(0, Submissions());
        await vm.ConfirmAsync();
        Assert.Equal(1, Submissions());
        Assert.Contains("exam-before-restore-", vm.DataStatus);

        File.WriteAllText(backup, "不是資料庫");
        await vm.RunDataActionAsync("restore");
        await vm.ConfirmAsync();
        Assert.Contains(LocalizationService.T("DaRestoreInvalid"), vm.DataStatus);
        Assert.Equal(1, Submissions());
    });

    [Fact]
    public Task Open_logs_opens_the_log_folder() => UiHost.Run(async () =>
    {
        string? opened = null;
        await new SettingsViewModel { OpenFolder = path => { opened = path; return Task.CompletedTask; } }.OpenLogsAsync();
        Assert.Equal(LoggerService.LogDirectory, opened);
    });

    [Fact]
    public Task Restore_defaults_asks_first_and_keeps_api_keys() => UiHost.Run(async () =>
    {
        UiHost.ApplySettings(s =>
        {
            s.OpenAiApiKey = "fake-openai";
            s.ClaudeApiKey = "fake-claude";
            s.CustomAiProviders.Add(new CustomAiProvider { Name = "Mine" });
            s.QuestionsPerExam = 40;
        });
        var vm = new SettingsViewModel();
        vm.RequestResetSettings();
        Assert.Equal(40, new LocalSettingsService().Load().QuestionsPerExam);

        await vm.ConfirmAsync();
        var saved = new LocalSettingsService().Load();
        Assert.Equal((new AppSettings().QuestionsPerExam, "fake-openai", "fake-claude"), (saved.QuestionsPerExam, saved.OpenAiApiKey, saved.ClaudeApiKey));
        Assert.Equal("Mine", Assert.Single(saved.CustomAiProviders).Name);
        Assert.Equal("fake-openai", vm.OpenAiApiKey);
    });

    [Fact]
    public Task Update_check_opens_the_download_page_only_when_there_is_a_newer_version() => UiHost.Run(async () =>
    {
        var opened = new List<string>();
        var vm = new SettingsViewModel
        {
            OpenUrl = url => { opened.Add(url); return Task.CompletedTask; },
            FetchLatestVersion = () => Task.FromResult(new Version(0, 1, 0))
        };
        await vm.CheckUpdatesAsync();
        Assert.Equal(LocalizationService.T("UpdateLatest"), vm.UpdateStatus);
        vm.FetchLatestVersion = () => Task.FromException<Version>(new HttpRequestException("offline"));
        await vm.CheckUpdatesAsync();
        Assert.Contains("offline", vm.UpdateStatus);
        Assert.Empty(opened);

        vm.FetchLatestVersion = () => Task.FromResult(new Version(99, 0, 0));
        await vm.CheckUpdatesAsync();
        await vm.SendFeedbackAsync();
        Assert.Equal(new[] { UpdateService.ReleasesUrl, UpdateService.IssuesUrl }, opened);
    });

    [Fact]
    public Task Last_updated_comes_from_the_database() => UiHost.Run(() =>
    {
        Assert.Equal(LocalizationService.T("NoBankYet"), new SettingsViewModel().LastSyncDate);
        var problem = UiHost.AddProblem("P1");
        Assert.Equal(problem.UpdatedAt.ToString("yyyy-MM-dd"), new SettingsViewModel().LastSyncDate);
        return Task.CompletedTask;
    });

    [Fact]
    public void PickProblems_prefers_the_difficulty_and_respects_the_order_setting()
    {
        var problems = Enumerable.Range(1, 30).Select(i => new Problem { ProblemCode = $"P{i:D2}", Difficulty = i % 3 + 1 }).ToList();
        var hard = ExamViewModel.PickProblems(problems, 10, "困難", false, new Random(1));
        Assert.All(hard, p => Assert.Equal(3, p.Difficulty));
        Assert.Equal(hard.OrderBy(p => p.ProblemCode), hard);

        // 指定難度只有 10 題，不足的以其他難度補滿
        var mixed = ExamViewModel.PickProblems(problems, 15, "困難", true, new Random(1));
        Assert.Equal(15, mixed.Distinct().Count());
        Assert.All(mixed.Take(10), p => Assert.Equal(3, p.Difficulty));

        Assert.True(ExamViewModel.PickProblems(problems, 30, "全部", true, new Random(1)).Take(10).Select(p => p.Difficulty).Distinct().Count() > 1);
    }

    [Fact]
    public Task Hidden_countdown_reappears_for_the_last_five_minutes() => UiHost.Run(async () =>
    {
        UiHost.ApplySettings(s => s.EnableCountdown = false);
        UiHost.AddProblem("P1");
        using var exam = new ExamViewModel();
        await exam.StartExamAsync(60, "TEST", 1);
        Assert.False(exam.IsTimerVisible);
        exam.RemainingSeconds = 300;
        Assert.True(exam.IsTimerVisible);
    });

    [PythonFact]
    public Task Hidden_answers_do_not_reveal_the_result_until_the_exam_ends() => UiHost.Run(async () =>
    {
        UiHost.ApplySettings(s => s.ShowAnswerOnSubmit = false);
        UiHost.AddProblem("P1");
        UiHost.AddProblem("P2");
        using var exam = new ExamViewModel { SelectedLanguage = "Python" };
        await exam.StartExamAsync(60, "TEST", 2);
        exam.UserCode = "print('wrong')";
        await exam.SubmitAnswerAsync();

        Assert.Equal(LocalizationService.T("JudgeSubmittedHidden"), exam.LastSubmissionStatusText);
        Assert.Equal((string.Empty, string.Empty, false, false), (exam.LastSubmissionDetailText, exam.OutputResult, exam.IsJudgeOk, exam.IsJudgeFail));
        // 結算畫面與紀錄仍有完整結果
        Assert.Contains("wrong", Assert.Single(exam.ExamSubmissions).OutputResult);
    });

    [PythonFact]
    public Task Shortcuts_work_while_the_editor_has_focus() => UiHost.Run(async () =>
    {
        UiHost.AddProblem("P1");
        UiHost.AddProblem("P2");
        var exam = new ExamViewModel { SelectedLanguage = "Python" };
        await exam.StartExamAsync(60, "TEST", 2);
        exam.UserCode = "print(input())";
        var window = new Window { Content = new ExamView { DataContext = exam }, Width = 1280, Height = 800 };
        window.Show();
        await UiHost.Settle();
        window.Descendants<TextEditor>().First().TextArea.Focus();

        window.KeyPress(Key.Enter, RawInputModifiers.Control, PhysicalKey.Enter, null);
        await UiHost.WaitFor(() => exam.IsNotJudging && exam.OutputResult.Contains("Status: OK"), "試跑完成");
        Assert.Equal("print(input())", exam.UserCode); // 沒有插入換行

        window.KeyPress(Key.Enter, RawInputModifiers.Control | RawInputModifiers.Shift, PhysicalKey.Enter, null);
        await UiHost.WaitFor(() => exam.AnsweredCount == 1, "提交完成");
        Assert.Equal(1, exam.CorrectCount);
        window.Close();
        exam.Dispose();
    });

    [Fact]
    public Task Navigation_shortcuts_open_settings_and_home() => UiHost.Run(async () =>
    {
        var (window, vm) = UiHost.OpenMainWindow();
        window.KeyPress(Key.OemComma, RawInputModifiers.Control, PhysicalKey.Comma, null);
        await UiHost.Settle();
        Assert.IsType<SettingsViewModel>(vm.CurrentView);
        window.KeyPress(Key.H, RawInputModifiers.Control, PhysicalKey.H, null);
        await UiHost.Settle();
        Assert.IsType<HomeViewModel>(vm.CurrentView);
        UiHost.Close(window, vm);
    });
}
