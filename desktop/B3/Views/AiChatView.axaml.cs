using System;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Threading;
using B3.ViewModels;

namespace B3.Views;

/// <summary>
/// AI 聊天室畫面 - Enter 送出、Shift+Enter 換行、串流時自動捲到最新訊息
/// (使用者往上捲動閱讀舊訊息時不會被拉回底部)、程式碼區塊一鍵複製
/// </summary>
public partial class AiChatView : UserControl
{
    private AiChatViewModel? _vm;
    private bool _stickToBottom = true;

    public AiChatView()
    {
        InitializeComponent();

        // Tunnel：在 TextBox 把 Enter 當成換行處理之前先攔截
        Composer.AddHandler(KeyDownEvent, OnComposerKeyDown, RoutingStrategies.Tunnel);
        Scroller.ScrollChanged += OnScrollChanged;
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (_vm != null)
        {
            _vm.ScrollRequested -= OnScrollRequested;
            _vm.Messages.CollectionChanged -= OnMessagesChanged;
        }

        _vm = DataContext as AiChatViewModel;
        if (_vm != null)
        {
            _vm.ScrollRequested += OnScrollRequested;
            _vm.Messages.CollectionChanged += OnMessagesChanged;
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        // 回到頁面時重新讀取設定 (使用者可能剛在設定頁換了模型)
        _vm?.RefreshProvider();
    }

    private void OnComposerKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || e.KeyModifiers.HasFlag(KeyModifiers.Shift) || _vm == null)
        {
            return;
        }

        e.Handled = true;
        if (_vm.SendCommand.CanExecute(null))
        {
            _vm.SendCommand.Execute(null);
        }
    }

    // 使用者自己捲動 (內容高度沒變) 時，依是否靠近底部決定要不要自動跟隨
    private void OnScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if (Math.Abs(e.ExtentDelta.Y) < 0.5)
        {
            _stickToBottom = Scroller.Extent.Height - (Scroller.Offset.Y + Scroller.Viewport.Height) < 40;
        }
    }

    private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // 新增訊息 (自己送出或收到回答的泡泡) 一律捲到底
        if (e.Action == NotifyCollectionChangedAction.Add)
        {
            _stickToBottom = true;
        }
    }

    private void OnScrollRequested()
    {
        if (!_stickToBottom)
        {
            return;
        }

        // 等版面更新後再捲動，才抓得到新的內容高度
        Dispatcher.UIThread.Post(() => Scroller.ScrollToEnd(), DispatcherPriority.Background);
    }

    private async void OnCopyCodeClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string code } && TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard)
        {
            try
            {
                await clipboard.SetTextAsync(code);
            }
            catch (Exception ex)
            {
                B3.Services.LoggerService.LogError("複製程式碼失敗", ex);
            }
        }
    }
}
