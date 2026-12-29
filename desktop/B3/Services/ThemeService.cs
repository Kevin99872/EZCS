using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;
using B3.Localization;
using B3.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace B3.Services;

/// <summary>
/// 主題調色盤 - 一個主題的全部顏色 (色碼可含透明度 #AARRGGBB，毛玻璃主題以半透明面板呈現)
/// 新增主題只需在 ThemeService.All 加一筆，不必改任何畫面
/// </summary>
public sealed record ThemePalette(
    string Key,
    string ZhName,
    string EnName,
    string ZhDesc,
    string EnDesc,
    bool IsDark,
    bool IsGlass,
    string Primary,
    string PrimaryDark,
    string Surface,
    string PageBg,
    string SidebarBg,
    string MutedText,
    string Text,
    string TagBg,
    string TagAltBg,
    string IconBg,
    string SoftPanel,
    string CardBorder,
    string GlowA,
    string GlowB)
{
    public string Name => LocalizationService.Instance.CurrentLanguage == LocalizationService.EnUs ? EnName : ZhName;
    public string Description => LocalizationService.Instance.CurrentLanguage == LocalizationService.EnUs ? EnDesc : ZhDesc;
}

/// <summary>
/// 主題服務 - 主題清單、套用主題到全域資源、視窗毛玻璃與動畫設定
/// 連結: App.ApplySettings (套用) / MainWindow (毛玻璃、側欄動畫) / StyleViewModel (主題選擇)
/// </summary>
public static class ThemeService
{
    public const string SystemKey = "system";
    public const string DefaultKey = "dark";

    /// <summary>所有主題 (順序即樣式頁的顯示順序)</summary>
    public static IReadOnlyList<ThemePalette> All { get; } = new List<ThemePalette>
    {
        new("dark", "深色", "Dark", "經典深色，長時間練習不刺眼", "Classic dark, easy on the eyes",
            true, false,
            "#4C7ED6", "#355AA5", "#151A23", "#0F131A", "#121823", "#A1A8B3", "#E6E9EE",
            "#1E2A3D", "#222036", "#1B2434", "#121720", "#1F2633", "#2A4C7ED6", "#1EA15CFF"),

        new("light", "淺色", "Light", "明亮清爽的白色介面", "Bright and clean",
            false, false,
            "#2563EB", "#1D4ED8", "#FFFFFF", "#F3F4F6", "#F8FAFC", "#6B7280", "#111827",
            "#EEF2FF", "#F8FAFF", "#F1F5F9", "#FFFFFF", "#E5E7EB", "#1A2563EB", "#1438BDF8"),

        new(SystemKey, "跟隨系統", "Follow System", "依 Windows 深 / 淺色與強調色自動切換", "Matches Windows light/dark mode and accent",
            true, false,
            "#4C7ED6", "#355AA5", "#151A23", "#0F131A", "#121823", "#A1A8B3", "#E6E9EE",
            "#1E2A3D", "#222036", "#1B2434", "#121720", "#1F2633", "#2A4C7ED6", "#1EA15CFF"),

        new("glass-night", "毛玻璃・夜", "Frosted Night", "半透明面板透出桌面，深色毛玻璃", "Translucent dark frosted glass",
            true, true,
            "#5B84E8", "#4169CC", "#8C1A2030", "#990B0F18", "#A3141A28", "#AAB4C3", "#F0F3F8",
            "#4D2A3A5C", "#4D352A5C", "#1FFFFFFF", "#4D0E131D", "#26FFFFFF", "#556E9BFF", "#45C06CFF"),

        new("glass-day", "毛玻璃・晨", "Frosted Day", "明亮通透的淺色毛玻璃", "Bright translucent frosted glass",
            false, true,
            "#2563EB", "#1D4ED8", "#B3FFFFFF", "#80EEF2F8", "#B8F8FAFF", "#5B6473", "#0F172A",
            "#40A5B4FC", "#40F0ABFC", "#73FFFFFF", "#80FFFFFF", "#99FFFFFF", "#5560A5FA", "#45F472B6"),

        new("aurora", "極光", "Aurora", "青綠與紫色光暈的深色毛玻璃", "Dark glass with teal and violet glow",
            true, true,
            "#0D9488", "#0F766E", "#800F1B24", "#99071116", "#A00B1820", "#9FB3BF", "#E8F4F3",
            "#402DD4BF", "#40A78BFA", "#1FFFFFFF", "#4D0A141B", "#29FFFFFF", "#662DD4BF", "#55A78BFA"),

        new("ocean", "深海", "Ocean", "沉穩的深藍與青色點綴", "Deep navy with cyan accents",
            true, false,
            "#0E7EC4", "#0B679F", "#0F2233", "#0A1824", "#0C1D2B", "#93AABD", "#E3EEF6",
            "#123A55", "#1B2E4F", "#12304A", "#0D1C2A", "#1A3448", "#330E7EC4", "#2222D3EE"),

        new("forest", "森林", "Forest", "低飽和的墨綠色調", "Muted deep green",
            true, false,
            "#2F855A", "#276749", "#16211B", "#0F1712", "#121C16", "#9DB3A5", "#E4EFE7",
            "#1D3527", "#2A2F1E", "#1B2B21", "#121A15", "#213328", "#332F855A", "#22B7D35A"),

        new("twilight", "暮光紫", "Twilight", "神秘的紫色夜晚", "Mysterious violet night",
            true, false,
            "#7C5CDB", "#6344C4", "#1C1729", "#14101E", "#181324", "#ABA3C0", "#ECE8F5",
            "#2D2347", "#3A2140", "#261E3A", "#171222", "#2A2340", "#337C5CDB", "#22E879B9"),

        new("amber", "琥珀", "Amber", "溫暖的橘棕色調", "Warm orange and brown",
            true, false,
            "#C2410C", "#9A3412", "#1F1A16", "#16120F", "#1B1612", "#B5A99B", "#F2ECE4",
            "#3A2A1E", "#3A2526", "#2C221A", "#1A1511", "#2F261E", "#33F59E0B", "#22C2410C"),

        new("graphite", "石墨", "Graphite", "極簡中性灰，減少色彩干擾", "Minimal neutral gray",
            true, false,
            "#64748B", "#475569", "#1C1C1E", "#121214", "#18181A", "#A1A1AA", "#ECECEE",
            "#2A2A2E", "#2A2A2E", "#26262A", "#161618", "#2A2A2E", "#14FFFFFF", "#0FFFFFFF"),

        new("sakura", "櫻花", "Sakura", "柔和的粉色淺色主題", "Soft pink light theme",
            false, false,
            "#DB2777", "#BE185D", "#FFFFFF", "#FDF2F6", "#FFF7FA", "#7A6470", "#2B1621",
            "#FCE7F3", "#F3E8FF", "#FDE7F0", "#FFF9FB", "#F5D5E3", "#33F472B6", "#22A78BFA"),

        new("mint", "薄荷", "Mint", "清新的綠色淺色主題", "Fresh green light theme",
            false, false,
            "#0F766E", "#115E59", "#FFFFFF", "#F0F7F5", "#F6FBFA", "#5E716C", "#10231F",
            "#DDF3EE", "#E6F0FA", "#E3F2EE", "#F8FCFB", "#D4E7E2", "#2234D399", "#2238BDF8"),

        new("contrast", "高對比", "High Contrast", "純黑底白字，最清晰易讀", "Pure black and white for maximum legibility",
            true, false,
            "#005FCC", "#004AA0", "#000000", "#000000", "#000000", "#D0D0D0", "#FFFFFF",
            "#1A1A1A", "#1A1A1A", "#1A1A1A", "#0A0A0A", "#8A8A8A", "#00000000", "#00000000"),
    };

    /// <summary>目前套用的調色盤 (跟隨系統時為解析後的深 / 淺色版本)</summary>
    public static ThemePalette Current { get; private set; } = All[0];

    /// <summary>是否啟用毛玻璃 (使用者設定)</summary>
    public static bool TransparencyEnabled { get; private set; } = true;

    /// <summary>是否減少動畫 (使用者設定)</summary>
    public static bool ReduceMotion { get; private set; }

    /// <summary>主題或效果設定變更 - MainWindow 依此切換視窗毛玻璃與側欄動畫</summary>
    public static event Action? Changed;

    /// <summary>全站共用的頁面過渡 (線性淡入 + 微幅上移)</summary>
    public static FadeLiftTransition PageTransition { get; } = new();

    private static string _requestedKey = DefaultKey;
    private static bool _systemHooked;

    /// <summary>
    /// 將舊版設定值 (中文名稱) 轉成主題鍵值；無法辨識時回到預設深色
    /// (舊版預設值「藍色」不是有效主題，會造成主題錯亂)
    /// </summary>
    public static string NormalizeKey(string? name) => name switch
    {
        "深色" or "藍色" => "dark",
        "淺色" => "light",
        "系統設定" => SystemKey,
        _ when All.Any(p => p.Key == name) => name!,
        _ => DefaultKey
    };

    public static ThemePalette Get(string? key) => All.FirstOrDefault(p => p.Key == NormalizeKey(key)) ?? All[0];

    /// <summary>依設定套用主題、毛玻璃與動畫選項到 Application 資源</summary>
    public static void Apply(Application app, AppSettings settings)
    {
        _requestedKey = NormalizeKey(settings.ThemeName);
        TransparencyEnabled = settings.EnableTransparency;
        ReduceMotion = settings.ReduceMotion;
        PageTransition.Duration = ReduceMotion ? TimeSpan.Zero : TimeSpan.FromMilliseconds(170);

        HookSystemTheme(app);
        ApplyPalette(app, Resolve(app, _requestedKey));
    }

    /// <summary>「跟隨系統」時依 Windows 深 / 淺色與強調色組出實際調色盤</summary>
    private static ThemePalette Resolve(Application app, string key)
    {
        if (key != SystemKey)
        {
            return Get(key);
        }

        var colors = app.PlatformSettings?.GetColorValues();
        var isDark = colors?.ThemeVariant != PlatformThemeVariant.Light;
        var baseline = Get(isDark ? "dark" : "light");
        if (colors == null || colors.AccentColor1.A == 0)
        {
            return baseline with { Key = SystemKey };
        }

        var accent = colors.AccentColor1;
        return baseline with
        {
            Key = SystemKey,
            Primary = ToHex(accent),
            PrimaryDark = ToHex(Shade(accent, -0.18)),
            GlowA = ToHex(Color.FromArgb(0x2A, accent.R, accent.G, accent.B))
        };
    }

    private static void HookSystemTheme(Application app)
    {
        if (_systemHooked || app.PlatformSettings == null)
        {
            return;
        }

        _systemHooked = true;
        app.PlatformSettings.ColorValuesChanged += (_, _) =>
        {
            if (_requestedKey == SystemKey)
            {
                Avalonia.Threading.Dispatcher.UIThread.Post(() => ApplyPalette(app, Resolve(app, SystemKey)));
            }
        };
    }

    private static void ApplyPalette(Application app, ThemePalette p)
    {
        Current = p;
        var r = app.Resources;
        app.RequestedThemeVariant = p.IsDark ? ThemeVariant.Dark : ThemeVariant.Light;

        void Set(string name, string hex)
        {
            var color = Color.Parse(hex);
            r[name + "Color"] = color;
            r[name + "Brush"] = new SolidColorBrush(color);
        }

        Set("Primary", p.Primary);
        Set("PrimaryDark", p.PrimaryDark);
        Set("Surface", p.Surface);
        Set("PageBg", p.PageBg);
        Set("SidebarBg", p.SidebarBg);
        Set("MutedText", p.MutedText);
        Set("Text", p.Text);
        Set("TagBg", p.TagBg);
        Set("TagAltBg", p.TagAltBg);
        Set("IconBg", p.IconBg);
        Set("SoftPanel", p.SoftPanel);
        Set("CardBorder", p.CardBorder);

        // 不透明版本：視窗不支援毛玻璃時的底色、側欄浮出時的底色、彈出視窗底色
        var page = Color.Parse(p.PageBg);
        var surface = Color.Parse(p.Surface);
        r["PageBgOpaqueBrush"] = new SolidColorBrush(Opaque(page));
        r["SurfaceOpaqueBrush"] = new SolidColorBrush(Blend(surface, Opaque(page)));

        // 背景光暈 (靜態漸層，不做動畫，不吃效能)
        r["GlowABrush"] = Glow(Color.Parse(p.GlowA));
        r["GlowBBrush"] = Glow(Color.Parse(p.GlowB));

        // 首頁主視覺：主色斜向漸層
        var primary = Color.Parse(p.Primary);
        r["HeroBrush"] = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color.FromArgb(p.IsDark ? (byte)0x55 : (byte)0x30, primary.R, primary.G, primary.B), 0),
                new GradientStop(Color.FromArgb(0x10, primary.R, primary.G, primary.B), 1)
            }
        };

        // 拖拉面板時的落點預覽：半透明主色；線條在深色主題調亮，墨綠、石墨等低飽和主色才看得清楚
        r["DockPreviewBrush"] = new SolidColorBrush(Color.FromArgb(0x40, primary.R, primary.G, primary.B));
        r["DockActiveBrush"] = new SolidColorBrush(p.IsDark ? Shade(primary, 0.3) : primary);

        // 毛玻璃主題不加陰影 (半透明面板下的陰影會讓畫面髒，也省去陰影繪製成本)
        r["CardShadow"] = p.IsGlass || p.Key == "contrast"
            ? new BoxShadows()
            : BoxShadows.Parse(p.IsDark ? "0 8 24 0 #33000000" : "0 6 20 0 #14000000");

        // Fluent 內建控制項 (ToggleSwitch / CheckBox / TextBox 焦點框…) 的強調色跟著主題
        r["SystemAccentColor"] = primary;
        r["SystemAccentColorDark1"] = Shade(primary, -0.12);
        r["SystemAccentColorDark2"] = Shade(primary, -0.24);
        r["SystemAccentColorDark3"] = Shade(primary, -0.36);
        r["SystemAccentColorLight1"] = Shade(primary, 0.12);
        r["SystemAccentColorLight2"] = Shade(primary, 0.24);
        r["SystemAccentColorLight3"] = Shade(primary, 0.36);

        // Fluent Expander 標題列底色 / 外框
        r["ExpanderHeaderBackground"] = new SolidColorBrush(surface);
        r["ExpanderHeaderBorderBrush"] = new SolidColorBrush(Color.Parse(p.CardBorder));
        r["ExpanderContentBorderBrush"] = new SolidColorBrush(Color.Parse(p.CardBorder));

        Changed?.Invoke();
    }

    /// <summary>中心有色、邊緣透明的放射漸層 (柔和光暈)</summary>
    private static IBrush Glow(Color c) => new RadialGradientBrush
    {
        GradientStops =
        {
            new GradientStop(c, 0),
            new GradientStop(Color.FromArgb(0, c.R, c.G, c.B), 1)
        }
    };

    private static Color Opaque(Color c) => Color.FromArgb(0xFF, c.R, c.G, c.B);

    /// <summary>將半透明色疊在不透明底色上，取得視覺上相同的不透明色</summary>
    private static Color Blend(Color top, Color bottom)
    {
        var a = top.A / 255.0;
        byte Mix(byte t, byte b) => (byte)Math.Round(t * a + b * (1 - a));
        return Color.FromArgb(0xFF, Mix(top.R, bottom.R), Mix(top.G, bottom.G), Mix(top.B, bottom.B));
    }

    /// <summary>調亮 (amount &gt; 0) 或調暗 (amount &lt; 0) 顏色</summary>
    private static Color Shade(Color c, double amount)
    {
        byte Adjust(byte v) => amount >= 0
            ? (byte)Math.Round(v + (255 - v) * amount)
            : (byte)Math.Round(v * (1 + amount));
        return Color.FromArgb(c.A, Adjust(c.R), Adjust(c.G), Adjust(c.B));
    }

    private static string ToHex(Color c) => $"#{c.A:X2}{c.R:X2}{c.G:X2}{c.B:X2}";
}

/// <summary>
/// 頁面過渡 - 新頁面線性淡入並由下往上微移 14px，舊頁面同時淡出
/// 只動 Opacity 與 RenderTransform，由合成器處理，不觸發重新排版，成本很低
/// Duration 為 0 時直接切換 (減少動畫)
/// </summary>
public sealed class FadeLiftTransition : IPageTransition
{
    public TimeSpan Duration { get; set; } = TimeSpan.FromMilliseconds(170);

    public double Offset { get; set; } = 14;

    public async Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        if (to != null)
        {
            to.IsVisible = true;
        }

        if (Duration <= TimeSpan.Zero)
        {
            // 直接切換時也要把 Opacity 還原，避免容器停在上一次淡出的 0 (整頁空白)
            if (to != null)
            {
                to.Opacity = 1;
            }

            if (from != null)
            {
                from.IsVisible = false;
            }

            return;
        }

        var easing = new LinearEasing();
        var tasks = new List<Task>(2);

        if (from != null)
        {
            var fadeOut = new Animation
            {
                Duration = TimeSpan.FromTicks(Duration.Ticks * 2 / 3),
                Easing = easing,
                FillMode = FillMode.Forward,
                Children =
                {
                    new KeyFrame { Cue = new Cue(0), Setters = { new Setter(Visual.OpacityProperty, 1d) } },
                    new KeyFrame { Cue = new Cue(1), Setters = { new Setter(Visual.OpacityProperty, 0d) } }
                }
            };
            tasks.Add(fadeOut.RunAsync(from, cancellationToken));
        }

        if (to != null)
        {
            var fadeIn = new Animation
            {
                Duration = Duration,
                Easing = easing,
                FillMode = FillMode.Forward,
                Children =
                {
                    new KeyFrame
                    {
                        Cue = new Cue(0),
                        Setters = { new Setter(Visual.OpacityProperty, 0d), new Setter(Avalonia.Media.TranslateTransform.YProperty, Offset) }
                    },
                    new KeyFrame
                    {
                        Cue = new Cue(1),
                        Setters = { new Setter(Visual.OpacityProperty, 1d), new Setter(Avalonia.Media.TranslateTransform.YProperty, 0d) }
                    }
                }
            };
            tasks.Add(fadeIn.RunAsync(to, cancellationToken));
        }

        await Task.WhenAll(tasks);

        if (from != null && !cancellationToken.IsCancellationRequested)
        {
            from.IsVisible = false;
        }
    }
}
