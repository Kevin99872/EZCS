using B3.Localization;
using B3.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace B3.ViewModels;

/// <summary>訊息角色</summary>
public enum ChatRole
{
    User,
    Assistant
}

/// <summary>訊息中的一個片段：一般文字或程式碼區塊</summary>
public abstract record ChatSegment;

public sealed record TextSegment(string Text) : ChatSegment;

public sealed record CodeSegment(string Code, string Language) : ChatSegment
{
    /// <summary>區塊標題 (語言名稱)</summary>
    public string Header => string.IsNullOrWhiteSpace(Language) ? "code" : Language;
}

/// <summary>
/// 聊天室中的一則訊息。Content 為畫面顯示內容；ApiContent 為實際送給模型的內容
/// (例如快速提問在畫面上只顯示一句話，實際內容相同，但題目與程式碼放在系統提示)
/// </summary>
public sealed partial class ChatMessageItem : ObservableObject
{
    public ChatMessageItem(ChatRole role, string content, string? apiContent = null)
    {
        Role = role;
        this.content = content;
        _apiContent = apiContent;
        Time = DateTime.Now;
    }

    public ChatRole Role { get; }

    public bool IsUser => Role == ChatRole.User;

    public bool IsAssistant => Role == ChatRole.Assistant;

    private readonly string? _apiContent;

    /// <summary>實際送給模型的內容。未特別指定時跟著 Content 走 (助手回覆建立時還是空的，串流結束後才有內容)</summary>
    public string ApiContent => _apiContent ?? Content;

    public DateTime Time { get; }

    public string TimeText => Time.ToString("HH:mm");

    /// <summary>顯示內容 (串流回答時會持續更新)</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Segments))]
    [NotifyPropertyChangedFor(nameof(IsWaiting))]
    private string content;

    /// <summary>是否仍在接收回答</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWaiting))]
    private bool isStreaming;

    /// <summary>是否為錯誤訊息 (不會送給模型，並提供重試)</summary>
    [ObservableProperty]
    private bool isError;

    /// <summary>已送出但還沒收到任何內容 (顯示「思考中」)</summary>
    public bool IsWaiting => IsStreaming && string.IsNullOrEmpty(Content);

    /// <summary>依 Markdown 程式碼區塊切成的片段</summary>
    public IReadOnlyList<ChatSegment> Segments => ChatTextFormatter.Parse(Content);
}

/// <summary>
/// 解析模型回答：切出 ``` 程式碼區塊，並把常見的 Markdown 標記轉成純文字
/// (標題、粗體、項目符號)；串流中尚未關閉的程式碼區塊也會先顯示成程式碼
/// </summary>
public static class ChatTextFormatter
{
    private static readonly Regex Heading = new(@"^\s{0,3}#{1,6}\s+", RegexOptions.Compiled);
    private static readonly Regex Bullet = new(@"^(\s*)[-*]\s+", RegexOptions.Compiled);

    public static List<ChatSegment> Parse(string content)
    {
        var result = new List<ChatSegment>();
        if (string.IsNullOrEmpty(content))
        {
            return result;
        }

        var text = new StringBuilder();
        var code = new StringBuilder();
        var language = string.Empty;
        var inCode = false;

        void FlushText()
        {
            var value = text.ToString().Trim('\n', '\r', ' ');
            if (value.Length > 0)
            {
                result.Add(new TextSegment(value));
            }

            text.Clear();
        }

        foreach (var raw in content.Replace("\r\n", "\n").Split('\n'))
        {
            var trimmed = raw.TrimStart();
            if (trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                if (!inCode)
                {
                    FlushText();
                    inCode = true;
                    language = trimmed[3..].Trim();
                }
                else
                {
                    result.Add(new CodeSegment(code.ToString().TrimEnd('\n'), language));
                    code.Clear();
                    inCode = false;
                }

                continue;
            }

            if (inCode)
            {
                code.Append(raw).Append('\n');
            }
            else
            {
                text.Append(CleanLine(raw)).Append('\n');
            }
        }

        if (inCode)
        {
            if (code.Length > 0)
            {
                result.Add(new CodeSegment(code.ToString().TrimEnd('\n'), language));
            }
        }
        else
        {
            FlushText();
        }

        return result;
    }

    private static string CleanLine(string line)
    {
        line = Heading.Replace(line, string.Empty);
        line = Bullet.Replace(line, "$1• ");
        return line.Replace("**", string.Empty);
    }
}

/// <summary>目前討論的題目與提交 (用來組成給模型的系統提示)</summary>
public sealed record ChatContext(string ProblemCode, string Title, string Description, string Code, string Output, bool? IsCorrect);

/// <summary>
/// AI 聊天室 ViewModel - 多輪對話、串流顯示、可中途停止與重試
/// 對話上下文 (題目、使用者程式碼、判題結果) 放在系統提示，因此快速提問只需要一句話
/// 連結: AiChatView / AiChatService / ExamResultViewModel (提供對話主題)
/// </summary>
public sealed partial class AiChatViewModel : ViewModelBase
{
    /// <summary>送給模型的歷史訊息上限 (則數與字元數)，避免對話過長超過模型的上下文</summary>
    private const int MaxHistoryTurns = 20;
    private const int MaxHistoryChars = 24000;

    private readonly LocalSettingsService _settings = new();
    private readonly Func<ChatContext?> _contextProvider;
    private CancellationTokenSource? _cts;

    public AiChatViewModel(Func<ChatContext?>? contextProvider = null)
    {
        _contextProvider = contextProvider ?? (() => null);
        Messages.CollectionChanged += (_, _) => OnPropertyChanged(nameof(IsEmpty));
        RefreshProvider();
    }

    /// <summary>對話訊息</summary>
    public ObservableCollection<ChatMessageItem> Messages { get; } = new();

    /// <summary>快速提問</summary>
    public IReadOnlyList<string> QuickPrompts { get; } = new[]
    {
        LocalizationService.T("ChatQuick1"),
        LocalizationService.T("ChatQuick2"),
        LocalizationService.T("ChatQuick3"),
        LocalizationService.T("ChatQuick4")
    };

    /// <summary>輸入框內容</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SendCommand))]
    private string input = string.Empty;

    /// <summary>是否正在等待 / 接收回答</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SendCommand))]
    [NotifyCanExecuteChangedFor(nameof(SendQuickCommand))]
    [NotifyCanExecuteChangedFor(nameof(RetryCommand))]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    private bool isBusy;

    /// <summary>目前使用的模型，例如「Ollama · qwen2.5-coder:7b」</summary>
    [ObservableProperty]
    private string providerLabel = string.Empty;

    /// <summary>目前討論的題目 (由結算頁依選取的提交更新)</summary>
    [ObservableProperty]
    private string contextText = string.Empty;

    public bool IsEmpty => Messages.Count == 0;

    public bool IsIdle => !IsBusy;

    /// <summary>需要捲動到最新訊息 (畫面端訂閱)</summary>
    public event Action? ScrollRequested;

    /// <summary>重新讀取設定，更新顯示的模型名稱 (設定頁修改後回到聊天室時呼叫)</summary>
    public void RefreshProvider()
    {
        try
        {
            ProviderLabel = AiChatService.ResolveTarget(_settings.Load()).Label;
        }
        catch (Exception ex)
        {
            LoggerService.LogError("讀取 AI 設定失敗", ex);
            ProviderLabel = string.Empty;
        }
    }

    // ==================== 命令 ====================

    private bool CanSend() => !IsBusy && !string.IsNullOrWhiteSpace(Input);

    /// <summary>送出輸入框的訊息</summary>
    [RelayCommand(CanExecute = nameof(CanSend))]
    private async Task SendAsync()
    {
        var text = Input.Trim();
        Input = string.Empty;
        await AskAsync(text);
    }

    /// <summary>送出快速提問</summary>
    [RelayCommand(CanExecute = nameof(CanQuick))]
    private async Task SendQuickAsync(string? prompt)
    {
        if (!string.IsNullOrWhiteSpace(prompt))
        {
            await AskAsync(prompt);
        }
    }

    private bool CanQuick() => !IsBusy;

    /// <summary>中途停止回答 (已收到的內容會保留)</summary>
    [RelayCommand]
    private void Stop() => _cts?.Cancel();

    /// <summary>清除對話</summary>
    [RelayCommand]
    private void Clear()
    {
        _cts?.Cancel();
        Messages.Clear();
    }

    private bool CanRetry() => !IsBusy && Messages.Count > 0 && Messages[^1].IsError;

    /// <summary>重新送出上一則失敗的提問</summary>
    [RelayCommand(CanExecute = nameof(CanRetry))]
    private async Task RetryAsync()
    {
        if (Messages.Count == 0 || !Messages[^1].IsError)
        {
            return;
        }

        Messages.RemoveAt(Messages.Count - 1);
        var reply = new ChatMessageItem(ChatRole.Assistant, string.Empty) { IsStreaming = true };
        Messages.Add(reply);
        await StreamReplyAsync(reply);
    }

    partial void OnIsBusyChanged(bool value) => RetryCommand.NotifyCanExecuteChanged();

    // ==================== 對話流程 ====================

    private async Task AskAsync(string text)
    {
        if (IsBusy)
        {
            return;
        }

        Messages.Add(new ChatMessageItem(ChatRole.User, text));
        var reply = new ChatMessageItem(ChatRole.Assistant, string.Empty) { IsStreaming = true };
        Messages.Add(reply);
        await StreamReplyAsync(reply);
    }

    /// <summary>向模型取得回答並串流更新 reply；畫面更新節流到約每 60 毫秒一次，避免逐字重排版</summary>
    private async Task StreamReplyAsync(ChatMessageItem reply)
    {
        IsBusy = true;
        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        var latest = string.Empty;
        var removeReply = false;
        var clock = Stopwatch.StartNew();
        long lastUpdate = 0;

        ScrollRequested?.Invoke();
        try
        {
            var settings = _settings.Load();
            ProviderLabel = AiChatService.ResolveTarget(settings).Label;

            var history = BuildHistory(reply);
            var system = BuildSystemPrompt(_contextProvider());

            latest = await AiChatService.ChatAsync(settings, history, system, full =>
            {
                latest = full;
                if (clock.ElapsedMilliseconds - lastUpdate >= 60)
                {
                    lastUpdate = clock.ElapsedMilliseconds;
                    reply.Content = full;
                    ScrollRequested?.Invoke();
                }
            }, token);

            if (string.IsNullOrWhiteSpace(latest))
            {
                reply.IsError = true;
                latest = LocalizationService.T("AiEmptyReply");
            }
        }
        catch (OperationCanceledException)
        {
            // 使用者按停止：保留已收到的內容；一個字都沒收到就移除空白泡泡
            removeReply = string.IsNullOrWhiteSpace(latest);
        }
        catch (AiException ex)
        {
            reply.IsError = true;
            latest = WithError(latest, ex.Message);
        }
        catch (Exception ex)
        {
            LoggerService.LogError("AI 對話失敗", ex);
            reply.IsError = true;
            latest = WithError(latest, ex.Message);
        }
        finally
        {
            if (removeReply)
            {
                Messages.Remove(reply);
            }
            else
            {
                reply.Content = latest;
                reply.IsStreaming = false;
            }

            _cts?.Dispose();
            _cts = null;
            IsBusy = false;
            ScrollRequested?.Invoke();
        }
    }

    /// <summary>回答到一半中斷時保留已收到的內容，錯誤原因接在後面 (先關閉未結束的程式碼區塊)</summary>
    private static string WithError(string partial, string error)
    {
        if (string.IsNullOrWhiteSpace(partial))
        {
            return error;
        }

        var openCode = partial.Split('\n').Count(line => line.TrimStart().StartsWith("```", StringComparison.Ordinal)) % 2 == 1;
        return partial.TrimEnd() + (openCode ? "\n```" : string.Empty)
            + "\n\n" + string.Format(LocalizationService.T("AiInterruptedFmt"), error);
    }

    /// <summary>歷史訊息：不含本次回覆、錯誤訊息與空訊息，並限制總長度 (保留最近的)</summary>
    private List<ChatTurn> BuildHistory(ChatMessageItem current)
    {
        var turns = new List<ChatTurn>();
        var chars = 0;
        foreach (var message in Messages.Reverse())
        {
            if (message == current || message.IsError || string.IsNullOrWhiteSpace(message.ApiContent))
            {
                continue;
            }

            if (turns.Count >= MaxHistoryTurns || chars + message.ApiContent.Length > MaxHistoryChars)
            {
                break;
            }

            chars += message.ApiContent.Length;
            turns.Add(new ChatTurn(message.IsUser ? "user" : "assistant", message.ApiContent));
        }

        turns.Reverse();
        return turns;
    }

    /// <summary>系統提示：家教角色與回答原則，並附上目前討論的題目與使用者提交</summary>
    private static string BuildSystemPrompt(ChatContext? context)
    {
        var english = LocalizationService.Instance.CurrentLanguage == LocalizationService.EnUs;
        var sb = new StringBuilder();
        sb.AppendLine(english
            ? "You are an AI tutor for programming problems in IT certification exams (TQC, CPE, APCS and similar)."
            : "你是資訊相關證照考試 (TQC、CPE、APCS 等) 程式題的 AI 家教。");
        sb.AppendLine(english
            ? "- Answer concisely in English with clear bullet points."
            : "- 一律使用繁體中文回答，簡潔並條列清楚。");
        sb.AppendLine(english
            ? "- Guide the student: give hints and concepts first. Do not paste a complete solution unless the student explicitly asks."
            : "- 引導學生思考：先給提示與觀念；除非學生明確要求，否則不要一次貼出完整解答。");
        sb.AppendLine(english
            ? "- Put code in Markdown fenced code blocks."
            : "- 程式碼請放在 Markdown 程式碼區塊 (```)。");

        if (context != null)
        {
            sb.AppendLine();
            sb.AppendLine(english ? $"Current problem: {context.ProblemCode} {context.Title}" : $"目前討論的題目：{context.ProblemCode} {context.Title}");
            if (!string.IsNullOrWhiteSpace(context.Description))
            {
                sb.AppendLine(english ? "Problem statement:" : "題目說明：");
                sb.AppendLine(Truncate(context.Description, 3000));
            }

            if (!string.IsNullOrWhiteSpace(context.Code))
            {
                sb.AppendLine(english ? "The student's submitted code:" : "學生提交的程式碼：");
                sb.AppendLine("```");
                sb.AppendLine(Truncate(context.Code, 6000));
                sb.AppendLine("```");
            }

            if (context.IsCorrect.HasValue)
            {
                sb.AppendLine(english
                    ? $"Judge result: {(context.IsCorrect.Value ? "correct" : "wrong")}"
                    : $"判題結果：{(context.IsCorrect.Value ? "正確" : "錯誤")}");
            }

            if (!string.IsNullOrWhiteSpace(context.Output))
            {
                sb.AppendLine(english ? "Judge output:" : "判題輸出：");
                sb.AppendLine(Truncate(context.Output, 2000));
            }
        }

        return sb.ToString();
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max] + "\n…";
}
