using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using B3.Localization;
using B3.Models;
using B3.Services;
using System.Collections.ObjectModel;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace B3.ViewModels;

public partial class ExamResultViewModel : ViewModelBase, IDisposable
{
    private readonly OllamaService _ollamaService = new();
    private bool _isDisposed;

    public Action? RequestHomeNavigation { get; set; }

    [ObservableProperty]
    private string scoreGrade = string.Empty;

    [ObservableProperty]
    private int correctCount;

    [ObservableProperty]
    private int answeredCount;

    [ObservableProperty]
    private int totalProblems;

    [ObservableProperty]
    private string elapsedTimeText = string.Empty;

    [ObservableProperty]
    private int scorePercent;

    [ObservableProperty]
    private string lastSubmittedCode = string.Empty;

    [ObservableProperty]
    private string outputResult = string.Empty;

    [ObservableProperty]
    private ObservableCollection<Problem> examProblems = new();

    [ObservableProperty]
    private ObservableCollection<UserSubmission> examSubmissions = new();

    [ObservableProperty]
    private Problem? selectedExamProblem;

    [ObservableProperty]
    private UserSubmission? selectedSubmission;

    /// <summary>AI 聊天室 - 以目前選取的提交 (題目、程式碼、判題結果) 作為討論上下文</summary>
    public AiChatViewModel Chat { get; }

    public ExamResultViewModel()
    {
        Chat = new AiChatViewModel(BuildChatContext);
    }

    /// <summary>把選取的提交整理成聊天上下文；沒有選取提交時使用選取的考題</summary>
    private ChatContext? BuildChatContext()
    {
        if (SelectedSubmission?.Problem is { } problem)
        {
            return new ChatContext(problem.ProblemCode, problem.Title, problem.Description,
                SelectedSubmission.UserCode, SelectedSubmission.OutputResult, SelectedSubmission.IsCorrect);
        }

        if (SelectedExamProblem is { } selected)
        {
            return new ChatContext(selected.ProblemCode, selected.Title, selected.Description, string.Empty, string.Empty, null);
        }

        return null;
    }

    /// <summary>更新聊天室標題列顯示的討論對象</summary>
    private void UpdateChatContextText()
    {
        if (SelectedSubmission?.Problem is { } problem)
        {
            var result = LocalizationService.T(SelectedSubmission.IsCorrect ? "ResultCorrect" : "ResultWrong");
            Chat.ContextText = $"{problem.ProblemCode} · {result}";
        }
        else if (SelectedExamProblem is { } selected)
        {
            Chat.ContextText = selected.ProblemCode;
        }
        else
        {
            Chat.ContextText = string.Empty;
        }
    }

    /// <summary>切換提交時一併切換到該題，讓程式碼與下方的題目敘述一致</summary>
    partial void OnSelectedSubmissionChanged(UserSubmission? value)
    {
        if (value != null && ExamProblems.FirstOrDefault(p => p.ProblemId == value.ProblemId) is { } problem)
        {
            SelectedExamProblem = problem;
        }

        UpdateChatContextText();
    }

    partial void OnSelectedExamProblemChanged(Problem? value) => UpdateChatContextText();

    /// <summary>釋放資源（OllamaService 的 HttpClient）</summary>
    public void Dispose()
    {
        if (_isDisposed) return;
        _isDisposed = true;

        // 離開結算畫面時中止進行中的 AI 回答
        Chat.StopCommand.Execute(null);
        _ollamaService?.Dispose();
        GC.SuppressFinalize(this);
    }

    [RelayCommand]
    private void ReturnHome()
    {
        RequestHomeNavigation?.Invoke();
    }

    public void LoadFromExam(ExamViewModel source)
    {
        ScoreGrade = source.ScoreGrade;
        CorrectCount = source.CorrectCount;
        AnsweredCount = source.AnsweredCount;
        TotalProblems = source.TotalProblems;
        ElapsedTimeText = source.ElapsedTimeText;
        ScorePercent = source.ScorePercent;
        LastSubmittedCode = source.LastSubmittedCode;
        OutputResult = source.OutputResult;
        ExamProblems = new ObservableCollection<Problem>(source.ExamProblems);
        ExamSubmissions = new ObservableCollection<UserSubmission>(source.ExamSubmissions);
        // 先選第一題；有提交時再由 OnSelectedSubmissionChanged 換成最後一次提交的題目
        SelectedExamProblem = ExamProblems.Count > 0 ? ExamProblems[0] : null;
        SelectedSubmission = ExamSubmissions.Count > 0 ? ExamSubmissions[0] : null;
    }
}
