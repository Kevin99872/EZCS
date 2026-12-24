using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using B3.Localization;
using B3.ViewModels;
using B3.Views;
using SkiaSharp;

namespace EzcsRecorder;

/// <summary>
/// 攝影棚：持有主視窗，把滑鼠 / 鍵盤操作送進 Avalonia 的無頭平台，並把每一格畫面送給 ffmpeg
/// 游標與點擊波紋是後製疊上去的 (無頭平台沒有系統游標)，其餘畫面皆為程式實際繪製的結果
/// </summary>
internal sealed class Stage
{
    public const int Width = 1280, Height = 720, Fps = 30;
    public const double Scale = 1.5;

    private readonly string _lang;
    private readonly List<(double Start, string Text)> _captions = new();
    private readonly List<(double T, string Title)> _chapters = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private Process? _ffmpeg;
    private byte[] _buffer = Array.Empty<byte>();

    /// <summary>待寫入 ffmpeg 的畫面；在背景執行緒寫，繪圖不必等編碼 (上限 40 格約 330 MB)</summary>
    private readonly System.Collections.Concurrent.BlockingCollection<byte[]> _queue = new(40);
    private Task _writer = Task.CompletedTask;
    private int _frames;
    private long _paceBase;
    private int _paceFrames;
    private Point _cursor = new(900, 470);
    private int _rippleFrame = -1;
    private Point _ripple;
    private string? _posterPath;

    public MainWindow Window { get; }
    public MainWindowViewModel Vm { get; }
    public bool SpedUp { get; private set; }
    public double Time => _frames / (double)Fps;

    /// <summary>每輸出一格所經過的格數；等待 AI 時調高即為快轉</summary>
    private int _speed = 1;
    private int _skip;

    /// <summary>已經過的格數 (含未錄影時)；_repeated 為其中補上的重複格</summary>
    private long _ticks;
    private int _repeated;

    public Stage(string lang)
    {
        _lang = lang;
        Vm = new MainWindowViewModel();
        Window = new MainWindow { DataContext = Vm, Width = Width, Height = Height };
        Window.SetRenderScaling(Scale);
        Window.Show();
        Dispatcher.UIThread.RunJobs();
    }

    public string L(string zh, string en) => _lang == "zh" ? zh : en;

    // ==================== 錄影 ====================

    public void StartRecording(string ffmpeg, string output)
    {
        var info = new ProcessStartInfo(ffmpeg)
        {
            RedirectStandardInput = true, UseShellExecute = false, CreateNoWindow = true
        };
        foreach (var arg in new[]
                 {
                     "-hide_banner", "-loglevel", "error", "-y", "-f", "rawvideo", "-pix_fmt", "bgra",
                     "-s", $"{(int)(Width * Scale)}x{(int)(Height * Scale)}", "-r", Fps.ToString(), "-i", "-",
                     "-c:v", "libx264", "-preset", "ultrafast", "-crf", "8", "-pix_fmt", "yuv420p", output
                 })
        {
            info.ArgumentList.Add(arg);
        }

        _ffmpeg = Process.Start(info)!;
        var pipe = _ffmpeg.StandardInput.BaseStream;
        _writer = Task.Factory.StartNew(() =>
        {
            foreach (var bytes in _queue.GetConsumingEnumerable())
            {
                pipe.Write(bytes);
            }
        }, TaskCreationOptions.LongRunning);
        _clock.Restart();
        ResetPace();
    }

    public async Task StopRecording()
    {
        if (_ffmpeg == null)
        {
            return;
        }

        _queue.CompleteAdding();
        await _writer;
        _ffmpeg.StandardInput.Close();
        await _ffmpeg.WaitForExitAsync();
        Console.WriteLine($"影片 {Time:0.0}s，實際經過 {_clock.Elapsed.TotalSeconds:0.0}s，重複格 {_repeated}/{_frames}，ffmpeg 結束代碼 {_ffmpeg.ExitCode}");
        if (_ffmpeg.ExitCode != 0)
        {
            throw new InvalidOperationException("ffmpeg 編碼失敗");
        }

        _ffmpeg = null;
    }

    private void ResetPace()
    {
        _paceBase = _clock.ElapsedMilliseconds;
        _paceFrames = 0;
    }

    /// <summary>推進一格：處理 UI 工作、繪圖、疊上游標、送給編碼器，並等到這一格該出現的時間</summary>
    public async Task Frame()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        if (_ffmpeg != null && ++_skip >= _speed)
        {
            _skip = 0;
            Capture(true, _queue.Add);
            _frames++;
            if (_posterPath != null)
            {
                SavePng(_posterPath, true);
                _posterPath = null;
            }
        }

        if (_rippleFrame >= 0 && ++_rippleFrame > 14)
        {
            _rippleFrame = -1;
        }

        _paceFrames++;
        _ticks++;
        // 繪圖跟不上時重複上一格補足時間，讓倒數與動畫在影片裡維持真實速度 (錄製快轉段落時不補)
        for (var extra = 0; _ffmpeg != null && _speed == 1 && extra < 4 && Behind() > 1000 / Fps; extra++)
        {
            _queue.Add(_buffer);
            _frames++;
            _paceFrames++;
            _ticks++;
            _repeated++;
        }

        if (Behind() > 200)
        {
            ResetPace();
        }

        await Task.Delay((int)Math.Max(1, -Behind())); // 至少讓出一次執行緒，背景工作的後續才輪得到
    }

    /// <summary>落後真實時間多少毫秒 (負值代表超前)</summary>
    private long Behind() => _clock.ElapsedMilliseconds - _paceBase - _paceFrames * 1000L / Fps;

    /// <summary>維持畫面數秒</summary>
    public async Task Hold(double seconds)
    {
        for (var end = _ticks + seconds * Fps; _ticks < end;)
        {
            await Frame();
        }
    }

    public async Task Until(Func<bool> condition, string what, double timeoutSeconds = 40)
    {
        for (var i = 0; i < timeoutSeconds * Fps; i++)
        {
            if (condition())
            {
                return;
            }

            await Frame();
        }

        throw new TimeoutException("等待逾時: " + what);
    }

    /// <summary>以 n 倍速錄下一段等待 (會在 media.json 註明)</summary>
    public async Task FastForward(int speed, Func<Task> body)
    {
        _speed = speed;
        SpedUp = true;
        try
        {
            await body();
        }
        finally
        {
            _speed = 1;
        }
    }

    private void Capture(bool withCursor, Action<byte[]> use)
    {
        using var frame = Window.CaptureRenderedFrame() ?? throw new InvalidOperationException("沒有畫面");
        using var locked = frame.Lock();
        var size = locked.RowBytes * locked.Size.Height;
        _buffer = GC.AllocateUninitializedArray<byte>(size); // 每格一份：前一份可能還在佇列中

        if (withCursor)
        {
            var color = locked.Format == PixelFormat.Rgba8888 ? SKColorType.Rgba8888 : SKColorType.Bgra8888;
            using var surface = SKSurface.Create(new SKImageInfo(locked.Size.Width, locked.Size.Height, color, SKAlphaType.Premul), locked.Address, locked.RowBytes);
            DrawCursor(surface.Canvas);
            surface.Flush();
        }

        System.Runtime.InteropServices.Marshal.Copy(locked.Address, _buffer, 0, size);
        if (locked.Format == PixelFormat.Rgba8888)
        {
            for (var i = 0; i < size; i += 4)
            {
                (_buffer[i], _buffer[i + 2]) = (_buffer[i + 2], _buffer[i]);
            }
        }

        use(_buffer);
    }

    private void DrawCursor(SKCanvas canvas)
    {
        canvas.Scale((float)Scale);
        if (_rippleFrame >= 0)
        {
            var p = _rippleFrame / 14f;
            using var ring = new SKPaint
            {
                IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.5f,
                Color = new SKColor(0x2B, 0x3A, 0xC4, (byte)(200 * (1 - p)))
            };
            canvas.DrawCircle((float)_ripple.X, (float)_ripple.Y, 6 + 18 * p, ring);
        }

        using var path = SKPath.ParseSvgPathData("M0 0 L0 17 L4.2 13.2 L7 19.6 L9.8 18.4 L7 12.2 L12.6 12.2 Z");
        canvas.Translate((float)_cursor.X, (float)_cursor.Y);
        canvas.Scale(1.15f);
        using var fill = new SKPaint { IsAntialias = true, Color = SKColors.Black };
        using var edge = new SKPaint { IsAntialias = true, Color = SKColors.White, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f, StrokeJoin = SKStrokeJoin.Round };
        canvas.DrawPath(path, fill);
        canvas.DrawPath(path, edge);
        canvas.ResetMatrix();
    }

    public void SavePng(string path, bool withCursor = false)
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        Capture(withCursor, bytes =>
        {
            unsafe
            {
                fixed (byte* p = bytes)
                {
                    using var image = SKImage.FromPixelCopy(new SKImageInfo((int)(Width * Scale), (int)(Height * Scale), SKColorType.Bgra8888, SKAlphaType.Opaque), (IntPtr)p);
                    using var data = image.Encode(SKEncodedImageFormat.Png, 100);
                    using var file = File.Create(path);
                    data.SaveTo(file);
                }
            }
        });
    }

    /// <summary>把下一格存成封面圖</summary>
    public void Poster(string path) => _posterPath = path;

    // ==================== 字幕與章節 ====================

    public void Say(string zh, string en) => _captions.Add((Time, L(zh, en)));

    public void Chapter(string zh, string en) => _chapters.Add((Time, L(zh, en)));

    public void WriteCaptions(string path)
    {
        var text = new StringBuilder("WEBVTT\n\n");
        for (var i = 0; i < _captions.Count; i++)
        {
            var end = i + 1 < _captions.Count ? _captions[i + 1].Start - 0.05 : Time;
            text.Append($"{Stamp(_captions[i].Start)} --> {Stamp(end)}\n{_captions[i].Text}\n\n");
        }

        File.WriteAllText(path, text.ToString());
    }

    private static string Stamp(double s) => TimeSpan.FromSeconds(Math.Max(0, s)).ToString(@"hh\:mm\:ss\.fff");

    public void WriteMeta(string path)
    {
        var meta = new Dictionary<string, object> { ["duration"] = Math.Round(Time, 1) };
        if (SpedUp)
        {
            meta["spedUp"] = true;
        }

        if (_chapters.Count > 0)
        {
            meta["chapters"] = _chapters.Select(c => new Dictionary<string, object> { ["t"] = Math.Round(c.T, 1), ["title"] = c.Title }).ToArray();
        }

        File.WriteAllText(path, JsonSerializer.Serialize(meta));
    }

    // ==================== 操作 ====================

    public IEnumerable<T> All<T>() where T : Visual => Window.GetVisualDescendants().OfType<T>().Where(v => v.IsEffectivelyVisible);

    public Button Btn(string key)
    {
        var text = LocalizationService.T(key);
        return All<Button>().FirstOrDefault(b => b.Content as string == text) ?? throw new InvalidOperationException("找不到按鈕: " + text);
    }

    public Control Nav(string key) => All<ListBoxItem>().First(i => i.DataContext is NavItem n && n.Key == key);

    public Point Center(Visual v, double fx = 0.5, double fy = 0.5) =>
        v.TranslatePoint(new Point(v.Bounds.Width * fx, v.Bounds.Height * fy), Window) ?? throw new InvalidOperationException("控制項不在視窗內");

    /// <summary>游標以緩進緩出移動，途中每格都送出真正的滑鼠移動事件</summary>
    public async Task MoveTo(Point to)
    {
        var from = _cursor;
        var distance = Math.Sqrt(Math.Pow(to.X - from.X, 2) + Math.Pow(to.Y - from.Y, 2));
        var steps = (int)Math.Clamp(distance / 34, 6, 24);
        for (var i = 1; i <= steps; i++)
        {
            var t = i / (double)steps;
            var e = t < 0.5 ? 4 * t * t * t : 1 - Math.Pow(-2 * t + 2, 3) / 2;
            _cursor = new Point(from.X + (to.X - from.X) * e, from.Y + (to.Y - from.Y) * e);
            Window.MouseMove(_cursor);
            await Frame();
        }
    }

    public async Task Click(Point at)
    {
        Program.Log($"點擊 ({at.X:0}, {at.Y:0})");
        await MoveTo(at);
        await Hold(0.12);
        Window.MouseDown(at, MouseButton.Left);
        _ripple = at;
        _rippleFrame = 0;
        await Hold(0.07);
        Window.MouseUp(at, MouseButton.Left);
        await Frame();
    }

    public Task Click(Visual v, double fx = 0.5, double fy = 0.5) => Click(Center(v, fx, fy));

    public async Task Wheel(double dy, int ticks)
    {
        for (var i = 0; i < ticks; i++)
        {
            Window.MouseWheel(_cursor, new Vector(0, dy));
            await Frame();
            await Frame();
        }
    }

    public void Key(Key key, RawInputModifiers mods = RawInputModifiers.None)
    {
        Window.KeyPress(key, mods, PhysicalKey.None, null);
        Window.KeyRelease(key, mods, PhysicalKey.None, null);
    }

    /// <summary>逐字輸入；換行以 Enter 鍵送出 (由編輯器自己處理縮排)</summary>
    public async Task Type(string text, double charsPerSecond = 16)
    {
        var debt = 0.0;
        foreach (var c in text)
        {
            if (c == '\n')
            {
                Key(Avalonia.Input.Key.Enter);
            }
            else
            {
                Window.KeyTextInput(c.ToString());
            }

            debt += Fps / charsPerSecond;
            while (debt >= 1)
            {
                await Frame();
                debt--;
            }
        }
    }
}
