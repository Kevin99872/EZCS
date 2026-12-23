using System.Net;
using System.Net.Sockets;
using System.Text;
using Avalonia.Controls;
using B3.Data;
using B3.Localization;
using B3.Services;
using B3.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace B3.UiTests;

/// <summary>失敗情境：設定無法寫入、資料庫讀不到、AI 中斷或沒有回應，都必須讓使用者看得懂且不遺失資料</summary>
public class ViewModelFailureTests
{
    /// <summary>本機假 Ollama：先送出部分回答，再依情境中斷連線或一直不回應</summary>
    internal sealed class FakeOllama : IDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource _stop = new();

        public FakeOllama(string? partial)
        {
            _listener.Start();
            _ = Task.Run(async () =>
            {
                try
                {
                    while (true)
                    {
                        using var client = await _listener.AcceptTcpClientAsync(_stop.Token);
                        var stream = client.GetStream();
                        await stream.ReadAsync(new byte[65536], _stop.Token);
                        Connected.TrySetResult();
                        if (partial == null)
                        {
                            await Task.Delay(Timeout.Infinite, _stop.Token);
                        }

                        // 宣告的長度比實際送出的多，送完就斷線
                        var line = "{\"message\":{\"role\":\"assistant\",\"content\":\"" + partial + "\"},\"done\":false}\n";
                        await stream.WriteAsync(Encoding.UTF8.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: application/x-ndjson\r\nContent-Length: 100000\r\n\r\n" + line), _stop.Token);
                        await Task.Delay(300, _stop.Token);
                    }
                }
                catch
                {
                    // 測試結束時停止接聽
                }
            });
        }

        public TaskCompletionSource Connected { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public string Endpoint => $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}";

        public void Dispose()
        {
            _stop.Cancel();
            _listener.Stop();
        }
    }

    /// <summary>讓設定讀得到但寫不進去 (等同唯讀或磁碟已滿)：用資料夾佔住暫存檔名稱，Windows 與 Linux 都有效</summary>
    private sealed class LockSettings : IDisposable
    {
        private readonly DirectoryInfo _blocker = Directory.CreateDirectory(UiTestEnvironment.SettingsFile + ".tmp");

        public void Dispose() => _blocker.Delete();
    }

    private static async Task WithBrokenDatabase(Func<Task> test)
    {
        using var db = new ExamDbContext();
        await db.Database.ExecuteSqlRawAsync("ALTER TABLE Problems RENAME TO ProblemsHidden");
        try
        {
            await test();
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE ProblemsHidden RENAME TO Problems");
        }
    }

    [Fact]
    public Task Broken_ai_stream_keeps_the_partial_answer() => UiHost.Run(async () =>
    {
        using var server = new FakeOllama("Use a loop to add the numbers");
        UiHost.ApplySettings(s => s.OllamaEndpoint = server.Endpoint);
        var chat = new AiChatViewModel { Input = "hi" };

        await chat.SendCommand.ExecuteAsync(null);

        var reply = chat.Messages[^1];
        Assert.True(reply.IsError);
        Assert.False(reply.IsStreaming);
        Assert.StartsWith("Use a loop to add the numbers", reply.Content);
        Assert.True(reply.Content.Length > "Use a loop to add the numbers".Length + 5, "錯誤原因也要顯示: " + reply.Content);
        Assert.True(chat.RetryCommand.CanExecute(null));
    });

    [Fact]
    public Task Ai_question_is_cancelled_when_the_exam_page_closes() => UiHost.Run(async () =>
    {
        using var server = new FakeOllama(null);
        UiHost.ApplySettings(s => s.OllamaEndpoint = server.Endpoint);
        var exam = new ExamViewModel { AiQuestion = "why?" };

        var ask = exam.AskAiAsync();
        await UiHost.WaitFor(() => server.Connected.Task.IsCompleted, "連上假服務");
        exam.Dispose();

        await UiHost.WaitFor(() => ask.IsCompleted, "AI 呼叫被取消", 5000);
        await ask;
        Assert.False(exam.IsAiBusy);
        Assert.Equal(string.Empty, exam.AiAnswer);
    });

    [Fact]
    public Task Settings_that_cannot_be_saved_show_a_message() => UiHost.Run(async () =>
    {
        var (window, main) = UiHost.OpenMainWindow();
        await UiPages.GoTo(window, main, "settings-general");
        var vm = Assert.IsType<SettingsViewModel>(main.CurrentView);
        var reason = LocalizationService.T("SettingsSaveFailedFmt").Split('{')[0];
        bool Shown() => window.Descendants<TextBlock>().Any(t => t.IsEffectivelyVisible && t.Text?.StartsWith(reason) == true);

        using (new LockSettings())
        {
            vm.SaveSettings();
            await UiHost.Settle();
            Assert.True(Shown());
            vm.QuestionsPerExam = 30; // 自動儲存
            vm.ResetSettings();
            Assert.True(Shown());
        }

        // 恢復可寫後照常運作，訊息消失
        vm.QuestionsPerExam = 40;
        await UiHost.Settle();
        Assert.False(Shown());
        Assert.Equal(40, new LocalSettingsService().Load().QuestionsPerExam);
        UiHost.Close(window, main);
    });

    [Fact]
    public Task Choosing_a_local_model_reports_a_save_failure() => UiHost.Run(() =>
    {
        var vm = new LocalLlmViewModel();
        var item = new InstalledModelItem(new OllamaModelInfo("m:1b", 1, DateTime.Now, "1B", "Q4"));
        vm.InstalledModels.Add(item);
        using (new LockSettings())
        {
            vm.UseModelCommand.Execute(item);
        }

        Assert.True(vm.MessageIsError);
        Assert.NotEmpty(vm.Message);
        Assert.False(item.IsActive);
        return Task.CompletedTask;
    });

    [Fact]
    public Task Style_change_that_cannot_be_saved_shows_a_message() => UiHost.Run(async () =>
    {
        var (window, main) = UiHost.OpenMainWindow();
        await UiPages.GoTo(window, main, "style");
        var reason = LocalizationService.T("SettingsSaveFailedFmt").Split('{')[0];
        using (new LockSettings())
        {
            Assert.IsType<StyleViewModel>(main.CurrentView).FontSize = 16;
            await UiHost.Settle();
        }

        Assert.Contains(window.Descendants<TextBlock>(), t => t.IsEffectivelyVisible && t.Text?.StartsWith(reason) == true);
        UiHost.Close(window, main);
    });

    [Fact]
    public Task Template_that_cannot_be_written_shows_a_message() => UiHost.Run(async () =>
    {
        using var vm = new ImportViewModel();
        var path = Path.Combine(UiTestEnvironment.DataDir, "template.csv");
        await vm.DownloadTemplateAsync(path);
        Assert.Contains(path, vm.ImportStatusMessage);

        // 由 async void 的事件呼叫，丟出例外會讓程式直接結束
        using var busy = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
        await vm.DownloadTemplateAsync(path);
        Assert.StartsWith(LocalizationService.T("ImportTemplateFailedFmt").Split('{')[0], vm.ImportStatusMessage);
    });

    [Theory]
    [InlineData("zh-TW", "dark")]
    [InlineData("en-US", "light")]
    public Task Startup_error_window_shows_where_and_why(string language, string theme) => UiHost.Run(async () =>
    {
        UiHost.ApplySettings(s => { s.UiLanguage = language; s.ThemeName = theme; });
        var window = new Views.StartupErrorWindow(@"C:\Users\someone\AppData\Local\B3ExamSystem\data",
            new InvalidOperationException("outer", new IOException("SQLite Error 26: 'file is not a database'.")));
        window.Show();
        await UiHost.Settle();
        UiHost.Shot(window, "startup-error-" + language);

        var texts = window.Descendants<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text).ToList();
        Assert.Contains(LocalizationService.T("StartupDbErrorTitle"), texts);
        Assert.Contains(@"C:\Users\someone\AppData\Local\B3ExamSystem\data", texts);
        Assert.Contains("SQLite Error 26: 'file is not a database'.", texts);

        window.Descendants<Button>().Single(b => Equals(b.Content, LocalizationService.T("Close"))).RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Assert.False(window.IsVisible);
    });

    [Fact]
    public Task Home_does_not_say_no_banks_when_loading_failed() => UiHost.Run(async () =>
    {
        UiHost.AddProblem("P1");
        var (window, main) = (default(Views.MainWindow)!, default(MainWindowViewModel)!);
        await WithBrokenDatabase(async () =>
        {
            (window, main) = UiHost.OpenMainWindow();
            await UiPages.GoTo(window, main, "home");
            var texts = window.Descendants<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text).ToList();
            Assert.DoesNotContain(LocalizationService.T("NoBanksTitle"), texts);
            Assert.Contains(LocalizationService.T("HomeLoadFailedTitle"), texts);
            UiHost.Shot(window, "home-load-failed");
        });

        // 排除問題後按「重試」即可恢復，不必重新啟動
        var home = Assert.IsType<HomeViewModel>(main.CurrentView);
        var retry = window.Descendants<Button>().Single(b => b.IsEffectivelyVisible && Equals(b.Content, LocalizationService.T("Retry")));
        retry.Command!.Execute(null);
        await UiHost.WaitFor(() => home.SelectedCard != null, "重新載入");
        await UiHost.Settle();
        Assert.False(retry.IsEffectivelyVisible);
        UiHost.Close(window, main);
    });
}
