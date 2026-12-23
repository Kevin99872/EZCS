using Avalonia.Controls;
using Avalonia.Interactivity;
using System;

namespace B3.Views;

/// <summary>
/// 資料庫無法開啟時顯示的錯誤視窗 - 說明檔案位置與原因後結束程式，不會刪除或修改任何檔案
/// 連結: Program.Main / App.StartupError
/// </summary>
public partial class StartupErrorWindow : Window
{
    public StartupErrorWindow() : this(string.Empty, null)
    {
    }

    public StartupErrorWindow(string dataDirectory, Exception? error)
    {
        InitializeComponent();
        PathText.Text = dataDirectory;
        ReasonText.Text = error?.GetBaseException().Message ?? string.Empty;
    }

    private void OnCloseClicked(object? sender, RoutedEventArgs e) => Close();
}
