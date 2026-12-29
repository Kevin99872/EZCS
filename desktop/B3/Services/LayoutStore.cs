using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Avalonia.Threading;
using B3.Docking;

namespace B3.Services;

/// <summary>側欄的位置、展開寬度與收合狀態</summary>
public sealed record SidebarLayout(bool IsRight = false, double Width = SidebarLayout.DefaultWidth, bool IsCollapsed = false)
{
    public const double DefaultWidth = 224;
    public const double MinWidth = 180;
    public const double MaxWidth = 360;
}

/// <summary>layout.json 的內容</summary>
public sealed class LayoutData
{
    public int Version { get; set; }

    public WindowPlacement? Window { get; set; }

    public SidebarLayout? Sidebar { get; set; }

    /// <summary>頁面名稱 → 面板版面 (格式見 DockLayout)；沒有列出的頁面使用預設版面</summary>
    public Dictionary<string, string>? Pages { get; set; }
}

[JsonSourceGenerationOptions(WriteIndented = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(LayoutData))]
internal sealed partial class LayoutJson : JsonSerializerContext;

/// <summary>
/// 視窗與面板版面的存檔 (layout.json，與 settings.json 同一個資料夾)
/// 獨立成一個檔案：版面變動頻繁，損壞時也不會影響設定與 API Key
/// 讀取失敗、版本不符或內容不合法時一律退回預設版面，不擲出例外
/// 連結: DockHost (面板) / MainWindow (視窗) / MainWindowViewModel (側欄)
/// </summary>
public sealed class LayoutStore
{
    /// <summary>格式改變到舊資料無法沿用時加 1</summary>
    public const int CurrentVersion = 1;

    private readonly string _path;
    private readonly Dictionary<string, string> _pages = new();
    private DispatcherTimer? _timer;
    private WindowPlacement? _window;
    private SidebarLayout _sidebar = new();
    private bool _isDirty;

    public LayoutStore(string path)
    {
        _path = path;
        Load();
    }

    /// <summary>程式共用的存檔；第一次使用時才讀取</summary>
    public static LayoutStore Current { get; private set; } = new(DefaultPath);

    private static string DefaultPath => Path.Combine(AppPaths.SettingsDirectory, "layout.json");

    /// <summary>所有頁面的版面被還原成預設；顯示中的 DockHost 需要重新套用</summary>
    public event Action? PagesReset;

    /// <summary>主視窗一般狀態的位置與大小；沒有紀錄時為 null</summary>
    public WindowPlacement? Window
    {
        get => _window;
        set
        {
            if (_window != value)
            {
                _window = value;
                MarkDirty();
            }
        }
    }

    public SidebarLayout Sidebar
    {
        get => _sidebar;
        set
        {
            if (_sidebar != value)
            {
                _sidebar = value;
                MarkDirty();
            }
        }
    }

    /// <summary>重新從檔案讀取，等同程式重新啟動 (測試用)</summary>
    internal static void ReloadCurrent() => Current = new LayoutStore(DefaultPath);

    /// <summary>取得頁面的版面；沒有紀錄或內容不合法時為預設版面</summary>
    public DockLayout LoadPage(string key, DockLayout defaults)
    {
        if (_pages.TryGetValue(key, out var text))
        {
            try
            {
                var layout = DockLayout.Parse(text);
                layout.Reconcile(defaults);
                return layout;
            }
            catch (FormatException ex)
            {
                LoggerService.LogWarning($"頁面 {key} 的版面無法讀取，改用預設版面: {ex.Message}");
                _pages.Remove(key);
            }
        }

        return DockLayout.Parse(defaults.ToString());
    }

    /// <summary>記錄頁面的版面；與預設相同時不存，之後預設版面更新才會跟著變</summary>
    public void SavePage(string key, DockLayout layout, DockLayout defaults)
    {
        var text = layout.ToString();
        if (text == defaults.ToString())
        {
            if (!_pages.Remove(key))
            {
                return;
            }
        }
        else if (_pages.TryGetValue(key, out var old) && old == text)
        {
            return;
        }
        else
        {
            _pages[key] = text;
        }

        MarkDirty();
    }

    /// <summary>所有頁面還原成預設版面</summary>
    public void ResetPages()
    {
        _pages.Clear();
        MarkDirty();
        PagesReset?.Invoke();
    }

    /// <summary>立即寫入尚未存檔的變更 (關閉視窗時呼叫)</summary>
    public void Flush()
    {
        _timer?.Stop();
        if (!_isDirty)
        {
            return;
        }

        _isDirty = false;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            var data = new LayoutData { Version = CurrentVersion, Window = _window, Sidebar = _sidebar, Pages = _pages };

            // 先寫暫存檔再取代，寫到一半當機時原本的檔案仍然完整
            File.WriteAllText(_path + ".tmp", JsonSerializer.Serialize(data, LayoutJson.Default.LayoutData));
            File.Move(_path + ".tmp", _path, true);
        }
        catch (Exception ex)
        {
            // 版面存不了不影響使用，下次變更時再試
            LoggerService.LogWarning($"無法儲存版面: {ex.Message}");
        }
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(_path))
            {
                return;
            }

            var data = JsonSerializer.Deserialize(File.ReadAllText(_path), LayoutJson.Default.LayoutData);
            if (data?.Version != CurrentVersion)
            {
                LoggerService.LogWarning($"版面檔案的版本不符 ({data?.Version})，改用預設版面");
                return;
            }

            _window = data.Window;
            if (data.Sidebar is { } sidebar)
            {
                _sidebar = sidebar with
                {
                    Width = double.IsFinite(sidebar.Width) ? Math.Clamp(sidebar.Width, SidebarLayout.MinWidth, SidebarLayout.MaxWidth) : SidebarLayout.DefaultWidth
                };
            }

            foreach (var (key, text) in data.Pages ?? new())
            {
                // 檔案可能被手動改過，值為 null 時略過
                if (text != null)
                {
                    _pages[key] = text;
                }
            }
        }
        catch (Exception ex)
        {
            LoggerService.LogWarning($"版面檔案無法讀取，改用預設版面: {ex.Message}");
        }
    }

    /// <summary>停止變動一小段時間後才寫檔，拖拉過程不會一直寫入</summary>
    private void MarkDirty()
    {
        _isDirty = true;
        if (_timer == null)
        {
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            _timer.Tick += (_, _) => Flush();
        }

        _timer.Stop();
        _timer.Start();
    }
}
