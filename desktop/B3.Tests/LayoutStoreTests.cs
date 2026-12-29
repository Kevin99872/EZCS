using Avalonia;
using B3.Docking;
using B3.Services;

namespace B3.Tests;

/// <summary>layout.json 的儲存、還原與損壞時的退回；每個測試使用自己的暫存資料夾</summary>
public sealed class LayoutStoreTests : IDisposable
{
    private const string Default = "h(1:a,1:v(1:b,1:c))";
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "B3LayoutTests", Guid.NewGuid().ToString("N"));

    private string File_ => Path.Combine(_dir, "layout.json");

    public void Dispose()
    {
        if (Directory.Exists(_dir))
        {
            Directory.Delete(_dir, true);
        }
    }

    private LayoutStore Open() => new(File_);

    private LayoutStore OpenWith(string content)
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(File_, content);
        return Open();
    }

    private static DockLayout Defaults => DockLayout.Parse(Default);

    private static void AssertDefaults(LayoutStore store)
    {
        Assert.Null(store.Window);
        Assert.Equal(new SidebarLayout(), store.Sidebar);
        Assert.Equal(Defaults.ToString(), store.LoadPage("exam", Defaults).ToString());
    }

    [Fact]
    public void Everything_is_restored_after_a_restart()
    {
        var store = Open();
        AssertDefaults(store);

        var layout = Defaults;
        layout.Move("c", layout.Find("a")!, DockZone.Center);
        layout.SetClosed("b", true);
        store.SavePage("exam", layout, Defaults);
        store.Window = new WindowPlacement(-1500, 40, 1111.5, 777, true);
        store.Sidebar = new SidebarLayout(true, 300, true);
        store.Flush();

        var reopened = Open();
        Assert.Equal(layout.ToString(), reopened.LoadPage("exam", Defaults).ToString());
        Assert.Equal(Defaults.ToString(), reopened.LoadPage("practice", Defaults).ToString());
        Assert.Equal(store.Window, reopened.Window);
        Assert.Equal(store.Sidebar, reopened.Sidebar);
        Assert.Equal(new[] { "layout.json" }, Directory.GetFiles(_dir).Select(Path.GetFileName));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("{\"version\":1,\"pages\":{\"exam\":\"h(1:a")]
    [InlineData("{\"version\":0}")]
    [InlineData("{\"version\":999,\"sidebar\":{\"isRight\":true,\"width\":300},\"pages\":{\"exam\":\"a|b|c\"}}")]
    [InlineData("{\"version\":\"one\"}")]
    [InlineData("{\"version\":1,\"window\":\"big\"}")]
    [InlineData("{\"version\":1,\"window\":null,\"sidebar\":null,\"pages\":null}")]
    [InlineData("{\"version\":1,\"pages\":{\"exam\":null}}")]
    [InlineData("{\"version\":1,\"pages\":{\"exam\":\"h(1:a,1:a)\"}}")]
    [InlineData("{\"version\":1,\"pages\":[1,2]}")]
    [InlineData("\0\0\0\0")]
    public void Damaged_or_incompatible_files_fall_back_to_the_defaults(string content)
    {
        var store = OpenWith(content);
        AssertDefaults(store);

        // 之後仍能正常存檔並蓋掉損壞的內容
        store.Sidebar = new SidebarLayout(true);
        store.Flush();
        Assert.True(Open().Sidebar.IsRight);
    }

    [Fact]
    public void One_damaged_page_does_not_affect_the_others()
    {
        var store = OpenWith("{\"version\":1,\"pages\":{\"exam\":\"oops(\",\"practice\":\"a|b|c@1\"}}");
        Assert.Equal(Defaults.ToString(), store.LoadPage("exam", Defaults).ToString());
        Assert.Equal("a|b|c@1", store.LoadPage("practice", Defaults).ToString());
    }

    [Theory]
    [InlineData(-5, 180)]
    [InlineData(9999, 360)]
    [InlineData(250, 250)]
    public void Sidebar_width_is_clamped(double saved, double expected) =>
        Assert.Equal(expected, OpenWith($"{{\"version\":1,\"sidebar\":{{\"width\":{saved}}}}}").Sidebar.Width);

    [Fact]
    public void Returning_to_the_default_layout_removes_the_record()
    {
        var store = OpenWith("{\"version\":1,\"pages\":{\"exam\":\"a|b|c\"}}");
        store.SavePage("exam", Defaults, Defaults);
        store.Flush();
        Assert.DoesNotContain("exam", File.ReadAllText(File_));
    }

    [Fact]
    public void Resetting_clears_every_page_and_notifies()
    {
        var store = OpenWith("{\"version\":1,\"pages\":{\"exam\":\"a|b|c\",\"practice\":\"a|b|c\"}}");
        var notified = 0;
        store.PagesReset += () => notified++;
        store.ResetPages();
        store.Flush();
        Assert.Equal(1, notified);
        Assert.Equal(Defaults.ToString(), Open().LoadPage("practice", Defaults).ToString());
    }

    [Fact]
    public void A_file_that_cannot_be_written_does_not_throw()
    {
        // 目標路徑是資料夾，一定寫不進去
        Directory.CreateDirectory(File_);
        var store = Open();
        store.Sidebar = new SidebarLayout(true);
        store.Flush();
        Assert.True(store.Sidebar.IsRight);
    }
}

/// <summary>視窗位置：螢幕拔除、解析度改變、紀錄不合理時都要落在看得到的地方</summary>
public class WindowPlacementTests
{
    private static readonly Size Minimum = new(900, 600);
    private static readonly ScreenArea Main = new(new PixelRect(0, 0, 1920, 1040), 1);
    private static readonly ScreenArea Left = new(new PixelRect(-2560, 0, 2560, 1400), 1);
    private static readonly ScreenArea HighDpi = new(new PixelRect(0, 0, 2880, 1704), 2);

    private static WindowPlacement At(int x, int y, double w = 1200, double h = 800, bool max = false) => new(x, y, w, h, max);

    private static WindowPlacement? Fit(WindowPlacement? saved, params ScreenArea[] screens) => WindowPlacement.Fit(saved, screens, Minimum);

    [Fact]
    public void Visible_windows_are_left_alone()
    {
        Assert.Equal(At(100, 80), Fit(At(100, 80), Main));
        Assert.Equal(At(-2000, 200, max: true), Fit(At(-2000, 200, max: true), Main, Left));
        // 橫跨兩個螢幕、或刻意放到一半在外面，只要標題列拖得到就不動
        Assert.Equal(At(-600, 100), Fit(At(-600, 100), Main, Left));
        Assert.Equal(At(1700, 100), Fit(At(1700, 100), Main));
    }

    [Theory]
    [InlineData(-2000, 200)]
    [InlineData(5000, 5000)]
    [InlineData(100, -900)]
    [InlineData(1900, 100)]
    [InlineData(100, 1035)]
    [InlineData(-32000, -32000)]
    public void Windows_on_a_missing_screen_come_back_fully_visible(int x, int y)
    {
        var fitted = Fit(At(x, y, max: true), Main)!;
        Assert.True(Main.WorkingArea.Contains(new PixelRect(fitted.X, fitted.Y, (int)fitted.Width, (int)fitted.Height)), fitted.ToString());
        Assert.True(fitted.IsMaximized);
    }

    [Fact]
    public void A_window_larger_than_the_screen_is_shrunk()
    {
        var fitted = Fit(At(0, 0, 3000, 2000), Main)!;
        Assert.Equal((1920, 1040), (fitted.Width, fitted.Height));

        // 縮放 200% 的螢幕只有 1440x852 可用
        fitted = Fit(At(0, 0, 1800, 1000), HighDpi)!;
        Assert.Equal((1440, 852), (fitted.Width, fitted.Height));
        // 螢幕比最小視窗還小時維持最小尺寸，左上角仍在螢幕內
        fitted = Fit(At(500, 500), new ScreenArea(new PixelRect(0, 0, 800, 500), 1))!;
        Assert.Equal((0, 0, 900, 600), (fitted.X, fitted.Y, fitted.Width, fitted.Height));
    }

    [Fact]
    public void Unusable_records_are_ignored()
    {
        Assert.Null(Fit(null, Main));
        Assert.Null(Fit(At(0, 0)));
        Assert.Null(Fit(At(0, 0, double.NaN), Main));
        Assert.Null(Fit(At(0, 0, 0, 0), Main));
        Assert.Null(Fit(At(0, 0, -5, 800), Main));
        Assert.Null(Fit(At(0, 0, double.PositiveInfinity), Main));
        Assert.Null(Fit(At(int.MaxValue, 0), Main));
        Assert.Null(Fit(At(0, int.MinValue), Main));
    }
}
