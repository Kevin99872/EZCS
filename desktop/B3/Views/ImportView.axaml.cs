using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using B3.ViewModels;
using System.Linq;
using System.Threading.Tasks;

namespace B3.Views;

public partial class ImportView : UserControl
{
    public ImportView()
    {
        InitializeComponent();
        DragDrop.SetAllowDrop(this, true);
        AddHandler(DragDrop.DragOverEvent, OnSpreadsheetDragOver);
        AddHandler(DragDrop.DropEvent, OnSpreadsheetDrop);
    }

    private ImportViewModel? ViewModel => DataContext as ImportViewModel;

    private async void OnPickSpreadsheetClicked(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null)
        {
            return;
        }

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = B3.Localization.LocalizationService.T("ImportPickTitle"),
            AllowMultiple = true,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Spreadsheet")
                {
                    Patterns = new[] { "*.csv", "*.xlsx", "*.xls" }
                }
            }
        });

        if (files.Count == 0 || ViewModel == null)
        {
            return;
        }

        await ViewModel.PreviewSpreadsheetsAsync(files.Select(file => file.Path.LocalPath).ToList());
    }

    /// <summary>把檔案拖進表單匯入分頁即可載入 (可一次拖多個)</summary>
    private void OnSpreadsheetDragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy : DragDropEffects.None;
    }

    private async void OnSpreadsheetDrop(object? sender, DragEventArgs e)
    {
        var files = e.DataTransfer.TryGetFiles()?.Select(file => file.Path.LocalPath).ToList();
        if (files == null || files.Count == 0 || ViewModel == null)
        {
            return;
        }

        await ViewModel.PreviewSpreadsheetsAsync(files);
    }

    private async void OnPreviewSpreadsheetClicked(object? sender, RoutedEventArgs e)
    {
        if (ViewModel == null)
        {
            return;
        }

        // 重新解析目前選取的檔案 (顯示用的路徑文字不一定是單一檔案)
        await ViewModel.ReloadSelectedFilesAsync();
    }

    private async void OnImportSpreadsheetClicked(object? sender, RoutedEventArgs e)
    {
        if (ViewModel == null)
        {
            return;
        }

        await ViewModel.ImportSpreadsheetAsync();
    }

    private async void OnDownloadTemplateClicked(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null || ViewModel == null)
        {
            return;
        }

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = B3.Localization.LocalizationService.T("ImportSaveTemplateTitle"),
            SuggestedFileName = "problem-import-template.csv",
            DefaultExtension = ".csv"
        });

        if (file == null)
        {
            return;
        }

        var localPath = file.Path.LocalPath;
        await ViewModel.DownloadTemplateAsync(localPath);
    }
}
