using System;
using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Threading;
using B3.ViewModels;

namespace B3.Views;

/// <summary>檔案管理對話框 - 開啟時聚焦輸入框；關閉後由 CodeWorkspaceView 把焦點接回編輯器</summary>
public partial class FileDialogView : UserControl
{
    private EditorWorkspace? _workspace;

    public FileDialogView()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (_workspace != null)
        {
            _workspace.PropertyChanged -= OnWorkspacePropertyChanged;
        }

        _workspace = DataContext as EditorWorkspace;
        if (_workspace != null)
        {
            _workspace.PropertyChanged += OnWorkspacePropertyChanged;
        }
    }

    private void OnWorkspacePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(EditorWorkspace.IsDialogOpen))
        {
            Dispatcher.UIThread.Post(FocusDialog, DispatcherPriority.Input);
        }
    }

    // 刪除確認時聚焦取消鈕，其他聚焦輸入框
    private void FocusDialog()
    {
        if (_workspace is not { IsDialogOpen: true })
        {
            return;
        }

        if (!_workspace.IsNameDialog)
        {
            DialogCancelButton.Focus();
            return;
        }

        DialogNameBox.Focus();
        // 改名時預先選取主檔名，方便直接覆寫
        var name = DialogNameBox.Text ?? string.Empty;
        var dot = name.LastIndexOf('.');
        DialogNameBox.SelectionStart = 0;
        DialogNameBox.SelectionEnd = dot > 0 ? dot : name.Length;
    }
}
