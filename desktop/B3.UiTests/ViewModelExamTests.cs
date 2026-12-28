using B3.Data;
using B3.Models;
using B3.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace B3.UiTests;

/// <summary>考試流程：開始、提交、逾時、結束，以及判題結果晚到時的處理</summary>
public class ViewModelExamTests
{
    /// <summary>讓判題停在執行中，直到 Release() 才放行；以此重現「結果晚到」</summary>
    private sealed class Gate : IDisposable
    {
        private readonly string _dir = Directory.CreateDirectory(Path.Combine(UiTestEnvironment.DataDir, "gate-" + Guid.NewGuid().ToString("N"))).FullName;

        private string Started => Path.Combine(_dir, "started");
        private string Go => Path.Combine(_dir, "go");

        /// <summary>執行後先等待放行，再把輸入原樣輸出 (答案正確)</summary>
        public string Code =>
            "import os, time\n" +
            $"open(r'{Started}', 'w').close()\n" +
            "for _ in range(400):\n" +
            $"    if os.path.exists(r'{Go}'):\n" +
            "        break\n" +
            "    time.sleep(0.01)\n" +
            "print(input())\n";

        public Task WaitStarted() => UiHost.WaitFor(() => File.Exists(Started), "程式開始執行");

        public void Release() => File.WriteAllText(Go, string.Empty);

        public void Dispose() => Release();
    }

    private static async Task<ExamViewModel> StartExam(int questions, string examType = "TEST", int minutes = 60)
    {
        var exam = new ExamViewModel { SelectedLanguage = "Python" };
        await exam.StartExamAsync(minutes, examType, questions);
        Assert.True(exam.IsExamActive);
        return exam;
    }

    private static int SavedSubmissions()
    {
        using var db = new ExamDbContext();
        return db.UserSubmissions.AsNoTracking().Count();
    }

    [PythonFact]
    public Task Result_arriving_after_the_exam_ended_is_discarded() => UiHost.Run(async () =>
    {
        UiHost.AddProblem("P1");
        UiHost.AddProblem("P2");
        var exam = await StartExam(2);
        using var gate = new Gate();
        exam.UserCode = gate.Code;

        var submit = exam.SubmitAnswerAsync();
        await gate.WaitStarted();
        exam.EndExam();
        var outputAtEnd = exam.OutputResult;
        gate.Release();
        await submit;

        Assert.True(exam.IsExamFinished);
        Assert.Equal(0, exam.CorrectCount);
        Assert.Equal(0, exam.AnsweredCount);
        Assert.Empty(exam.ExamSubmissions);
        Assert.Equal(0, SavedSubmissions());
        Assert.Equal(outputAtEnd, exam.OutputResult);
        Assert.False(exam.IsJudging);
        exam.Dispose();
    });

    [PythonFact]
    public Task Result_from_a_previous_exam_is_not_credited_to_the_next_one() => UiHost.Run(async () =>
    {
        UiHost.AddProblem("OLD1", "OLD");
        UiHost.AddProblem("NEW1", "NEW");
        UiHost.AddProblem("NEW2", "NEW");
        var exam = await StartExam(1, "OLD");
        using var gate = new Gate();
        exam.UserCode = gate.Code;

        var submit = exam.SubmitAnswerAsync();
        await gate.WaitStarted();
        exam.EndExam();
        await exam.StartExamAsync(60, "NEW", 2);
        Assert.True(exam.IsNotJudging, "新考試一開始就必須能提交");
        var current = exam.CurrentProblem;
        gate.Release();
        await submit;

        Assert.True(exam.IsExamActive);
        Assert.Same(current, exam.CurrentProblem);
        Assert.Equal(1, exam.CurrentProblemNumber);
        Assert.Equal(0, exam.CorrectCount);
        Assert.Equal(0, exam.AnsweredCount);
        Assert.Empty(exam.ExamSubmissions);
        Assert.Equal(0, SavedSubmissions());

        // 新考試的作答照常計分
        exam.UserCode = "print(input())";
        await exam.SubmitAnswerAsync();
        Assert.Equal(1, exam.CorrectCount);
        Assert.Equal("NEW", Assert.Single(exam.ExamSubmissions).Problem!.ExamType);
        exam.Dispose();
    });

    [PythonFact]
    public Task Late_result_after_time_is_up_does_not_change_the_result_page() => UiHost.Run(async () =>
    {
        UiHost.AddProblem("P1");
        UiHost.AddProblem("P2");
        var (window, vm) = UiHost.OpenMainWindow();
        var home = Assert.IsType<HomeViewModel>(vm.CurrentView);
        await UiHost.WaitFor(() => home.SelectedCard != null, "首頁卡片");
        await vm.StartExamFromCardAsync(home.SelectedCard!);
        var exam = Assert.IsType<ExamViewModel>(vm.CurrentView);
        await exam.StartExamAsync(60, "TEST", 2);
        exam.SelectedLanguage = "Python";
        using var gate = new Gate();
        exam.UserCode = gate.Code;

        var submit = exam.SubmitAnswerAsync();
        await gate.WaitStarted();
        exam.RemainingSeconds = 1;
        await UiHost.WaitFor(() => vm.CurrentView is ExamResultViewModel, "時間到自動結束");
        gate.Release();
        await submit;

        var result = Assert.IsType<ExamResultViewModel>(vm.CurrentView);
        Assert.Equal(0, result.CorrectCount);
        Assert.Empty(result.ExamSubmissions);
        Assert.Equal(0, exam.CorrectCount);
        Assert.DoesNotContain("disposed", exam.OutputResult, StringComparison.OrdinalIgnoreCase);
        Assert.False(exam.IsJudgeFail);
        Assert.Equal(0, SavedSubmissions());
        UiHost.Close(window, vm);
    });

    [PythonFact]
    public Task Changing_language_while_judging_does_not_affect_the_running_submission() => UiHost.Run(async () =>
    {
        UiHost.AddProblem("P1", cases: 2);
        UiHost.AddProblem("P2", cases: 2);
        var exam = await StartExam(2);
        using var gate = new Gate();
        exam.UserCode = gate.Code;

        var submit = exam.SubmitAnswerAsync();
        await gate.WaitStarted();
        exam.SelectedLanguage = "JavaScript";
        gate.Release();
        await submit;

        Assert.True(Assert.Single(exam.ExamSubmissions).IsCorrect, exam.ExamSubmissions[0].OutputResult);
        Assert.Equal(1, exam.CorrectCount);
        exam.Dispose();
    });

    [PythonFact]
    public Task Running_code_while_judging_does_not_unlock_the_question() => UiHost.Run(async () =>
    {
        UiHost.AddProblem("P1");
        UiHost.AddProblem("P2");
        var exam = await StartExam(2);
        var first = exam.CurrentProblem!;
        using var gate = new Gate();
        exam.UserCode = gate.Code;

        var submit = exam.SubmitAnswerAsync();
        await gate.WaitStarted();
        exam.UserCode = "print(1)";
        await exam.RunCodeAsync();
        Assert.True(exam.IsJudging);
        await exam.SkipProblem();
        Assert.Same(first, exam.CurrentProblem);

        gate.Release();
        await submit;
        Assert.Equal(first.ProblemId, Assert.Single(exam.ExamSubmissions).ProblemId);
        Assert.Equal(2, exam.CurrentProblemNumber);
        exam.Dispose();
    });

    [PythonFact]
    public Task Double_submit_is_judged_once() => UiHost.Run(async () =>
    {
        UiHost.AddProblem("P1");
        UiHost.AddProblem("P2");
        var exam = await StartExam(2);
        exam.UserCode = "print(input())";

        await Task.WhenAll(exam.SubmitAnswerAsync(), exam.SubmitAnswerAsync());

        Assert.Equal(1, exam.AnsweredCount);
        Assert.Equal(1, exam.CorrectCount);
        Assert.Equal(2, exam.CurrentProblemNumber);
        Assert.Equal(1, SavedSubmissions());
        exam.Dispose();
    });

    [PythonFact]
    public Task Submitting_every_question_finishes_with_the_right_score() => UiHost.Run(async () =>
    {
        UiHost.AddProblem("P1");
        UiHost.AddProblem("P2", expected: "2");
        var exam = await StartExam(2);
        var results = new List<ExamResultViewModel>();
        exam.RequestResultNavigation = results.Add;

        for (var i = 0; i < 2; i++)
        {
            exam.UserCode = "print(input())";
            await exam.SubmitAnswerAsync();
        }

        var result = Assert.Single(results);
        Assert.False(exam.IsExamActive);
        Assert.Equal((1, 2, 2, 50), (result.CorrectCount, result.AnsweredCount, result.TotalProblems, result.ScorePercent));
        Assert.True(result.ExamSubmissions.Single(s => s.Problem!.ProblemCode == "P1").IsCorrect);
        Assert.False(result.ExamSubmissions.Single(s => s.Problem!.ProblemCode == "P2").IsCorrect);

        exam.EndExam();
        Assert.Single(results);
        exam.Dispose();
        result.Dispose();
    });

    [Fact]
    public Task Result_page_keeps_the_problem_in_step_with_the_selected_submission() => UiHost.Run(async () =>
    {
        for (var i = 1; i <= 3; i++)
        {
            UiHost.AddProblem("P" + i);
        }

        var exam = await StartExam(3);
        // 沒有任何提交時選第一題
        using (var empty = new ExamResultViewModel())
        {
            empty.LoadFromExam(exam);
            Assert.Null(empty.SelectedSubmission);
            Assert.Same(exam.ExamProblems[0], empty.SelectedExamProblem);
        }

        // 與 SubmitAnswerAsync 相同，最新的提交放在最前面
        foreach (var problem in exam.ExamProblems.Take(2))
        {
            exam.ExamSubmissions.Insert(0, new UserSubmission { ProblemId = problem.ProblemId, Problem = problem, UserCode = problem.ProblemCode });
        }

        using var result = new ExamResultViewModel();
        result.LoadFromExam(exam);
        Assert.Same(exam.ExamSubmissions[0], result.SelectedSubmission);
        Assert.Same(exam.ExamProblems[1], result.SelectedExamProblem);

        result.SelectedSubmission = result.ExamSubmissions[1];
        Assert.Same(exam.ExamProblems[0], result.SelectedExamProblem);

        // 仍可單獨查看沒有提交的題目
        result.SelectedExamProblem = result.ExamProblems[2];
        Assert.Same(exam.ExamSubmissions[1], result.SelectedSubmission);
        exam.Dispose();
    });

    [Fact]
    public Task Exam_ends_once_when_time_runs_out() => UiHost.Run(async () =>
    {
        UiHost.AddProblem("P1");
        var exam = await StartExam(1);
        var navigations = 0;
        exam.RequestResultNavigation = _ => navigations++;

        exam.RemainingSeconds = 1;
        Assert.True(exam.IsTimeLow);
        await UiHost.WaitFor(() => exam.IsExamFinished, "時間到");
        await UiHost.Settle(1300);

        Assert.Equal(1, navigations);
        Assert.Equal(0, exam.RemainingSeconds);
        Assert.Null(exam.CurrentProblem);
        exam.Dispose();
    });

    [Fact]
    public Task Double_click_on_start_opens_one_exam() => UiHost.Run(async () =>
    {
        UiHost.AddProblem("P1");
        UiHost.AddProblem("P2");
        var exam = new ExamViewModel { EditableExamType = "TEST", EditableQuestionCount = 2 };

        await Task.WhenAll(exam.StartExam(), exam.StartExam());

        Assert.True(exam.IsExamActive);
        Assert.Equal(1, exam.CurrentProblemNumber);
        Assert.Equal(2, exam.ExamProblems.Count);
        exam.Dispose();
    });

    [Fact]
    public Task Disposing_during_the_countdown_never_starts_the_exam() => UiHost.Run(async () =>
    {
        UiHost.AddProblem("P1");
        var exam = new ExamViewModel { EditableExamType = "TEST", EditableQuestionCount = 1 };
        var start = exam.StartExam();
        Assert.True(exam.IsPreparingExam);

        exam.Dispose();
        await start;

        Assert.False(exam.IsExamActive);
        Assert.Equal(string.Empty, exam.OutputResult);
    });

    [Fact]
    public Task Leaving_or_starting_twice_while_the_bank_loads_is_safe() => UiHost.Run(async () =>
    {
        UiHost.AddProblem("P1");
        var left = new ExamViewModel();
        var start = left.StartExamAsync(10, "TEST", 1);
        left.Dispose();
        await start;
        Assert.False(left.IsExamActive);

        var exam = new ExamViewModel();
        await Task.WhenAll(exam.StartExamAsync(10, "TEST", 1), exam.StartExamAsync(10, "TEST", 1));
        Assert.True(exam.IsExamActive);
        Assert.Equal((1, 1), (exam.CurrentProblemNumber, exam.TotalProblems));
        exam.Dispose();

        // 沒有題庫時要回到可以重新設定的狀態，不可停在準備中
        var empty = new ExamViewModel { EditableExamType = "NONE", EditableQuestionCount = 1 };
        await empty.StartExam();
        Assert.False(empty.IsPreparingExam);
        Assert.False(empty.IsExamActive);
        empty.Dispose();
    });

    [Fact]
    public Task Cancelling_the_countdown_returns_home_and_never_starts_the_exam() => UiHost.Run(async () =>
    {
        UiHost.AddProblem("P1");
        var (window, vm) = UiHost.OpenMainWindow();
        var home = Assert.IsType<HomeViewModel>(vm.CurrentView);
        await UiHost.WaitFor(() => home.SelectedCard != null, "首頁卡片");
        await vm.StartExamFromCardAsync(home.SelectedCard!);
        var exam = Assert.IsType<ExamViewModel>(vm.CurrentView);

        var start = exam.StartExam();
        Assert.False(vm.CanNavigate);
        exam.CancelExamSetup();
        await start;

        Assert.False(exam.IsExamActive);
        Assert.True(vm.CanNavigate);
        Assert.IsType<HomeViewModel>(vm.CurrentView);
        Assert.Equal("home", vm.SelectedMainItem?.Key);
        UiHost.Close(window, vm);
    });

    [Fact]
    public Task Sidebar_is_locked_during_the_exam_and_selects_home_after_the_result() => UiHost.Run(async () =>
    {
        UiHost.AddProblem("P1");
        var (window, vm) = UiHost.OpenMainWindow();
        await UiPages.GoTo(window, vm, "exam");
        var exam = Assert.IsType<ExamViewModel>(vm.CurrentView);

        vm.NavigateToPage("bank");
        vm.OpenSettings();
        Assert.Same(exam, vm.CurrentView);

        exam.EndExam();
        var result = Assert.IsType<ExamResultViewModel>(vm.CurrentView);
        Assert.True(vm.CanNavigate);
        result.ReturnHomeCommand.Execute(null);

        Assert.IsType<HomeViewModel>(vm.CurrentView);
        Assert.Equal("home", vm.SelectedMainItem?.Key);
        UiHost.Close(window, vm);
    });

    [Fact]
    public Task Switching_the_editor_language_keeps_code_the_user_wrote() => UiHost.Run(async () =>
    {
        UiHost.AddProblem("P1");
        var exam = await StartExam(1);

        // 未動過的範例程式會跟著語言更換
        exam.SelectedLanguage = "Java";
        Assert.Contains("class", exam.UserCode);

        exam.UserCode = "// my own work";
        exam.SelectedLanguage = "C++";
        Assert.Equal("// my own work", exam.UserCode);
        exam.SelectedLanguage = "Python";
        Assert.Equal("// my own work", exam.UserCode);
        exam.Dispose();
    });
}
