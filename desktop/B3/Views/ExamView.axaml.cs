using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using B3.ViewModels;

namespace B3.Views;

/// <summary>
/// 考試頁 - 編輯器與語法著色由共用元件 CodeWorkspaceView 處理
/// </summary>
public partial class ExamView : UserControl
{
    public ExamView()
    {
        InitializeComponent();
        // 在 Tunnel 階段攔截，否則焦點在編輯器時 Ctrl+Enter 會先被當成換行
        AddHandler(KeyDownEvent, OnShortcutKeyDown, RoutingStrategies.Tunnel);
    }

    /// <summary>Ctrl+Enter 試跑、Ctrl+Shift+Enter 提交 (清單見 SettingsViewModel.KeyBindings)</summary>
    private void OnShortcutKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || !e.KeyModifiers.HasFlag(KeyModifiers.Control) || DataContext is not ExamViewModel { IsExamActive: true } vm)
        {
            return;
        }

        e.Handled = true;
        var command = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? vm.SubmitAnswerCommand : vm.RunCodeCommand;
        if (vm.IsNotJudging && command.CanExecute(null))
        {
            command.Execute(null);
        }
    }
}
