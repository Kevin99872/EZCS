using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using AvaloniaEdit;
using B3.Docking;
using B3.Localization;
using B3.Services;
using B3.ViewModels;
using B3.Views;

namespace B3.UiTests;

/// <summary>以模擬的滑鼠與鍵盤操作面板：拖拉、合併、互換、調整大小、收合、關閉、還原，以及重新啟動後的記憶</summary>
public class UiDockTests
{
    // ==================== 工具 ====================

    private static async Task<(MainWindow Window, MainWindowViewModel Vm, DockHost Host)> Open(string page = "exam", double width = 1280, double height = 800)
    {
        if (!UiHostHasProblems)
        {
            UiHost.AddProblem("P1");
            UiHost.AddProblem("P2");
        }

        var (window, vm) = UiHost.OpenMainWindow(width, height);
        await UiPages.GoTo(window, vm, page);
        return (window, vm, window.CurrentDockHost!);
    }

    private static bool UiHostHasProblems
    {
        get
        {
            using var db = new B3.Data.ExamDbContext();
            return db.Problems.Any();
        }
    }

    /// <summary>關閉視窗並重新讀取 layout.json，等同結束程式再開啟</summary>
    private static async Task<(MainWindow Window, MainWindowViewModel Vm, DockHost Host)> Restart(MainWindow window, MainWindowViewModel vm, string page = "exam")
    {
        UiHost.Close(window, vm);
        LayoutStore.ReloadCurrent();
        return await Open(page);
    }

    private static Rect On(Visual visual, Visual window) => new Rect(visual.Bounds.Size).TransformToAABB(visual.TransformToVisual(window)!.Value);

    private static DockTab Tab(DockHost host, string pane) => host.GroupViews.SelectMany(g => g.Tabs).Single(t => t.Pane.Id == pane);

    private static DockPane Pane(DockHost host, string id) => host.Panes.Single(p => p.Id == id);

    private static async Task Drag(MainWindow window, Point from, Point to, RawInputModifiers modifiers = RawInputModifiers.None, bool drop = true)
    {
        window.MouseMove(from);
        window.MouseDown(from, MouseButton.Left, modifiers);
        window.MouseMove(from + (to - from) / 2, modifiers | RawInputModifiers.LeftMouseButton);
        window.MouseMove(to, modifiers | RawInputModifiers.LeftMouseButton);
        if (drop)
        {
            window.MouseUp(to, MouseButton.Left, modifiers);
        }

        await UiHost.Settle(40);
    }

    /// <summary>把分頁拖到目標面板內的相對位置 (0~1)</summary>
    private static Task DragTab(MainWindow window, DockHost host, string pane, string target, double x, double y, RawInputModifiers modifiers = RawInputModifiers.None, bool drop = true)
    {
        var tab = On(Tab(host, pane), window);
        var bounds = On(Pane(host, target), window);
        return Drag(window, new Point(tab.X + 20, tab.Center.Y), new Point(bounds.X + bounds.Width * x, bounds.Y + bounds.Height * y), modifiers, drop);
    }

    private static void AssertNothingLost(DockHost host, params string[] hidden)
    {
        Assert.Equal(host.Panes.Select(p => p.Id).Order(), host.Layout.Panes.Order());
        foreach (var pane in host.Panes.Where(p => !hidden.Contains(p.Id)))
        {
            Assert.True(pane.IsVisible && pane.Bounds.Width >= 60 && pane.Bounds.Height >= 60, $"{pane.Id} {pane.Bounds}");
            Assert.True(new Rect(host.Bounds.Size).Inflate(1).Contains(pane.Bounds), $"{pane.Id} 超出範圍 {pane.Bounds}");
        }
    }

    // ==================== 拖拉 ====================

    [Theory]
    [InlineData(0.05, 0.5, true, 0)]
    [InlineData(0.95, 0.5, true, 1)]
    [InlineData(0.5, 0.2, false, 0)]
    [InlineData(0.5, 0.95, false, 1)]
    public Task Dropping_on_a_side_places_the_pane_there(double x, double y, bool horizontal, int index) => UiHost.Run(async () =>
    {
        var (window, vm, host) = await Open();
        await DragTab(window, host, "tests", "editor", x, y);

        var moved = Pane(host, "tests").Bounds;
        var editor = Pane(host, "editor").Bounds;
        var gap = DockArranger.Gap;
        Assert.Equal(gap, horizontal ? (index == 0 ? editor.X - moved.Right : moved.X - editor.Right)
            : index == 0 ? editor.Y - moved.Bottom : moved.Y - editor.Bottom, 1);
        AssertNothingLost(host);
        UiHost.Close(window, vm);
    });

    [Fact]
    public Task Dropping_in_the_center_merges_and_shift_swaps() => UiHost.Run(async () =>
    {
        var (window, vm, host) = await Open();
        await DragTab(window, host, "output", "problem", 0.5, 0.55);
        Assert.Equal(new[] { "problem", "output" }, host.Layout.Find("problem")!.Panes);
        Assert.True(Pane(host, "output").IsVisible);
        Assert.False(Pane(host, "problem").IsVisible);

        // 點分頁切換
        var tab = On(Tab(host, "problem"), window);
        window.MouseDown(tab.Center, MouseButton.Left);
        window.MouseUp(tab.Center, MouseButton.Left);
        await UiHost.Settle(40);
        Assert.True(Pane(host, "problem").IsVisible);

        // 在分頁列內拖到最前面
        var output = On(Tab(host, "output"), window);
        await Drag(window, new Point(output.X + 20, output.Center.Y), new Point(On(Tab(host, "problem"), window).X + 2, output.Center.Y));
        Assert.Equal(new[] { "output", "problem" }, host.Layout.Find("problem")!.Panes);

        host.ResetLayout();
        await UiHost.Settle(40);
        var files = Pane(host, "files").Bounds;
        var problem = Pane(host, "problem").Bounds;
        await DragTab(window, host, "files", "problem", 0.5, 0.1, RawInputModifiers.Shift);
        Assert.Equal(problem, Pane(host, "files").Bounds);
        Assert.Equal(files, Pane(host, "problem").Bounds);
        UiHost.Close(window, vm);
    });

    [Fact]
    public Task Dropping_on_the_outer_edge_spans_the_whole_side() => UiHost.Run(async () =>
    {
        var (window, vm, host) = await Open();
        var area = On(host, window);
        var tab = On(Tab(host, "output"), window);
        await Drag(window, new Point(tab.X + 20, tab.Center.Y), new Point(area.Center.X, area.Bottom - 4));
        Assert.Equal(host.Bounds.Width, Pane(host, "output").Bounds.Width, 1);
        Assert.Equal(host.Bounds.Height, Pane(host, "output").Bounds.Bottom, 1);
        AssertNothingLost(host);
        UiHost.Close(window, vm);
    });

    [Fact]
    public Task Preview_is_shown_while_dragging_and_escape_or_leaving_cancels() => UiHost.Run(async () =>
    {
        var (window, vm, host) = await Open();
        var before = host.Layout.ToString();
        var preview = host.Children.OfType<Border>().Single(b => b.Classes.Contains("dock-preview"));

        await DragTab(window, host, "tests", "editor", 0.95, 0.5, drop: false);
        Assert.True(preview.IsVisible);
        var editor = Pane(host, "editor").Bounds;
        Assert.Equal(editor.Right, preview.Bounds.Right, 1);
        Assert.Equal(editor.Height, preview.Bounds.Height, 1);
        Assert.InRange(preview.Bounds.Width, editor.Width / 2 - 1, editor.Width / 2 + 1);
        UiHost.Shot(window, "dock-preview");

        window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        window.MouseUp(new Point(700, 400), MouseButton.Left);
        await UiHost.Settle(40);
        Assert.False(preview.IsVisible);
        Assert.Equal(before, host.Layout.ToString());

        // 放在面板區以外 (上方的計時列) 等於取消
        var tab = On(Tab(host, "tests"), window);
        await Drag(window, new Point(tab.X + 20, tab.Center.Y), new Point(700, 30));
        Assert.Equal(before, host.Layout.ToString());
        UiHost.Close(window, vm);
    });

    // ==================== 內容不遺失 ====================

    [Fact]
    public Task Editor_text_caret_undo_and_scroll_survive_every_kind_of_move() => UiHost.Run(async () =>
    {
        var (window, vm, host) = await Open();
        var exam = Assert.IsType<ExamViewModel>(vm.CurrentView);
        var editor = window.Descendants<TextEditor>().Single();
        var code = string.Join("\n", Enumerable.Range(1, 200).Select(i => $"line_{i} = {i}"));
        editor.Text = code;
        editor.Document.Insert(0, "# edited\n");
        editor.CaretOffset = 1234;
        editor.Select(1200, 34);
        editor.ScrollToLine(120);
        editor.TextArea.Focus();
        await UiHost.Settle(40);
        var scroll = editor.VerticalOffset;
        Assert.True(scroll > 0);

        void AssertIntact(string step)
        {
            Assert.Same(editor, window.Descendants<TextEditor>().Single());
            Assert.True(editor.Text == "# edited\n" + code, step);
            Assert.Equal((1200, 34), (editor.SelectionStart, editor.SelectionLength));
            Assert.Equal(editor.Text, exam.UserCode);
            Assert.Equal(scroll, editor.VerticalOffset, 1);
        }

        host.MovePane("editor", host.Layout.Find("problem")!, DockZone.Bottom);
        await UiHost.Settle(40);
        AssertIntact("移到旁邊");
        Assert.True(editor.TextArea.IsFocused);

        host.MovePane("editor", host.Layout.Find("output")!, DockZone.Center);
        host.ActivatePane("output");
        await UiHost.Settle(40);
        Assert.False(Pane(host, "editor").IsVisible);
        host.ActivatePane("editor");
        await UiHost.Settle(40);
        AssertIntact("切換分頁");

        host.SwapPanes("editor", "tests");
        host.SetPaneOpen("editor", false);
        await UiHost.Settle(40);
        host.SetPaneOpen("editor", true);
        host.ResetLayout();
        await UiHost.Settle(40);
        AssertIntact("關閉、重開與還原");

        editor.Undo();
        Assert.Equal(code, editor.Text);
        UiHost.Close(window, vm);
    });

    [PythonFact]
    public Task A_running_program_keeps_running_while_panes_move() => UiHost.Run(async () =>
    {
        var (window, vm, host) = await Open();
        var exam = Assert.IsType<ExamViewModel>(vm.CurrentView);
        exam.UserCode = "import time\ntime.sleep(1.5)\nprint('still here')";
        var run = exam.RunCodeCommand.ExecuteAsync(null);
        await UiHost.WaitFor(() => !exam.IsNotJudging, "開始執行");

        host.MovePane("output", host.Layout.Find("problem")!, DockZone.Left);
        host.SetPaneOpen("editor", false);
        await UiHost.Settle(40);
        Assert.False(exam.IsNotJudging);
        host.SetPaneOpen("output", false);
        await run;
        host.SetPaneOpen("output", true);
        await UiHost.Settle(40);
        Assert.Contains("still here", exam.OutputResult);
        Assert.Contains(Pane(host, "output").Descendants<SelectableTextBlock>(), t => t.Text?.Contains("still here") == true);
        UiHost.Close(window, vm);
    });

    // ==================== 大小、收合、關閉、還原 ====================

    [Fact]
    public Task Dragging_a_splitter_resizes_and_stops_at_the_minimum() => UiHost.Run(async () =>
    {
        var (window, vm, host) = await Open();
        var splitter = On(host.Splitters.Single(s => s.Classes.Contains("column") && s.Bounds.Height > host.Bounds.Height - 1), window).Center;
        var before = Pane(host, "problem").Bounds.Width;
        await Drag(window, splitter, splitter + new Point(60, 0));
        Assert.Equal(before + 60, Pane(host, "problem").Bounds.Width, 1);

        await Drag(window, splitter + new Point(60, 0), new Point(0, splitter.Y));
        Assert.Equal(Pane(host, "problem").MinPaneWidth, Pane(host, "problem").Bounds.Width, 1);
        AssertNothingLost(host);
        UiHost.Close(window, vm);
    });

    [Fact]
    public Task Collapsing_leaves_a_header_that_expands_again() => UiHost.Run(async () =>
    {
        var (window, vm, host) = await Open();
        // 上下堆疊：剩下標題列；左右並排：剩下直立窄條
        host.SetCollapsed(host.Layout.Find("tests")!, true);
        host.SetCollapsed(host.Layout.Find("files")!, true);
        await UiHost.Settle(40);
        UiHost.Shot(window, "dock-collapsed");
        Assert.Equal(DockArranger.HeaderSize, host.GroupViews.Single(g => g.Group == host.Layout.Find("tests")).Bounds.Height);
        var strip = host.GroupViews.Single(g => g.Group == host.Layout.Find("files"));
        Assert.Equal(DockArranger.HeaderSize, strip.Bounds.Width);
        AssertNothingLost(host, "tests", "files");

        foreach (var pane in new[] { "tests", "files" })
        {
            var tab = On(Tab(host, pane), window).Center;
            window.MouseDown(tab, MouseButton.Left);
            window.MouseUp(tab, MouseButton.Left);
            await UiHost.Settle(40);
        }

        AssertNothingLost(host);
        UiHost.Close(window, vm);
    });

    [Fact]
    public Task Closing_everything_offers_a_way_back() => UiHost.Run(async () =>
    {
        var (window, vm, host) = await Open();
        foreach (var pane in host.Panes.ToList())
        {
            host.SetPaneOpen(pane.Id, false);
        }

        await UiHost.Settle(40);
        UiHost.Shot(window, "dock-empty");
        var reset = window.Descendants<Button>().Single(b => Equals(b.Content, LocalizationService.T("DockReset")) && b.IsEffectivelyVisible);
        var center = On(reset, window).Center;
        window.MouseDown(center, MouseButton.Left);
        window.MouseUp(center, MouseButton.Left);
        await UiHost.Settle(40);
        AssertNothingLost(host);
        UiHost.Close(window, vm);
    });

    [Fact]
    public Task The_layout_menu_reopens_panes_and_works_during_an_exam() => UiHost.Run(async () =>
    {
        var (window, vm, host) = await Open();
        Assert.False(vm.CanNavigate);
        Assert.True(window.Descendants<Button>().Single(b => b.Name == "LayoutButton").IsEffectivelyEnabled);

        MenuItem Find(string header) => window.BuildLayoutMenu().OfType<MenuItem>().Single(i => Equals(i.Header, header));
        void Click(string header) => Find(header).RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));

        var title = Pane(host, "output").Title;
        Assert.True(Find(title).IsChecked);
        Click(title);
        Assert.False(Pane(host, "output").IsVisible);
        Assert.False(Find(title).IsChecked);
        Click(title);
        Assert.True(Pane(host, "output").IsVisible);

        Click(LocalizationService.T("SidebarToRight"));
        host.MovePaneToEdge("output", DockZone.Left);
        Click(LocalizationService.T("LayoutResetAll"));
        await UiHost.Settle(40);
        Assert.False(vm.IsSidebarRight);
        Assert.Equal(DockLayout.Parse(host.DefaultLayout).ToString(), host.Layout.ToString());
        UiHost.Close(window, vm);
    });

    [Fact]
    public Task Every_menu_action_works_without_dragging() => UiHost.Run(async () =>
    {
        var (window, vm, host) = await Open();
        void Click(string pane, params string[] path)
        {
            var items = host.BuildPaneMenu(Pane(host, pane)).OfType<MenuItem>();
            MenuItem? item = null;
            foreach (var header in path)
            {
                item = items.First(i => Equals(i.Header, header));
                items = (item.ItemsSource ?? Array.Empty<object>()).OfType<MenuItem>();
            }

            item!.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
        }

        string T(string key) => LocalizationService.T(key);
        Click("tests", T("DockMergeWith"), Pane(host, "output").Title);
        Assert.Contains("output", host.Layout.Find("tests")!.Panes);
        Click("tests", T("DockSwapWith"), Pane(host, "problem").Title);
        Assert.Contains("output", host.Layout.Find("problem")!.Panes);
        Click("tests", T("DockMoveTo"), T("DockLeft"));
        await UiHost.Settle(40);
        Assert.Equal(host.Bounds.Height, Pane(host, "tests").Bounds.Height, 1);
        Click("files", T("DockCollapse"));
        Assert.False(Pane(host, "files").IsVisible);
        Click("files", T("DockExpand"));
        Click("files", T("DockClose"));
        Assert.True(host.Layout.IsClosed("files"));
        Click("tests", T("DockReset"));
        await UiHost.Settle(40);
        AssertNothingLost(host);
        UiHost.Close(window, vm);
    });

    // ==================== 記憶 ====================

    [Theory]
    [InlineData("exam")]
    [InlineData("question")]
    [InlineData("exam-result")]
    [InlineData("style")]
    public Task Each_page_remembers_its_layout_after_a_restart(string page) => UiHost.Run(async () =>
    {
        var (window, vm, host) = await Open(page);
        var panes = host.Layout.Panes.ToList();
        host.MovePaneToEdge(panes[0], DockZone.Right);
        host.MovePane(panes[1], host.Layout.Find(panes[2])!, DockZone.Center);
        host.SetCollapsed(host.Layout.Find(panes[0])!, true);
        var splitter = host.Splitters.FirstOrDefault();
        if (splitter != null)
        {
            var center = On(splitter, window).Center;
            await Drag(window, center, center + (splitter.Classes.Contains("column") ? new Point(25, 0) : new Point(0, 25)));
        }

        host.SetPaneOpen(panes[^1], false);
        await UiHost.Settle(40);
        var layout = host.Layout.ToString();
        var bounds = host.Panes.Where(p => p.IsVisible).Select(p => (p.Id, p.Bounds)).ToList();
        Assert.NotEqual(DockLayout.Parse(host.DefaultLayout).ToString(), layout);

        (window, vm, host) = await Restart(window, vm, page);
        Assert.Equal(layout, host.Layout.ToString());
        foreach (var (id, expected) in bounds)
        {
            var actual = Pane(host, id).Bounds;
            Assert.True(Math.Abs(actual.X - expected.X) < 1.5 && Math.Abs(actual.Width - expected.Width) < 1.5
                        && Math.Abs(actual.Y - expected.Y) < 1.5 && Math.Abs(actual.Height - expected.Height) < 1.5, $"{id}: {expected} → {actual}");
        }

        host.ResetLayout();
        (window, vm, host) = await Restart(window, vm, page);
        Assert.Equal(DockLayout.Parse(host.DefaultLayout).ToString(), host.Layout.ToString());
        Assert.True(UiLogSink.Instance.Entries.Count == 0, string.Join("\n", UiLogSink.Instance.Entries));
        UiHost.Close(window, vm);
    });

    [Theory]
    [InlineData("garbage")]
    [InlineData("{\"version\":1,\"window\":{\"x\":99999,\"y\":-99999,\"width\":-1,\"height\":1e300},\"pages\":{\"exam\":\"h(1:nope,1:h(\"}}")]
    [InlineData("{\"version\":7,\"pages\":{\"exam\":\"problem\"}}")]
    public Task A_damaged_file_still_opens_the_default_layout(string content) => UiHost.Run(async () =>
    {
        File.WriteAllText(UiTestEnvironment.LayoutFile, content);
        LayoutStore.ReloadCurrent();
        var (window, vm, host) = await Open();
        AssertNothingLost(host);
        Assert.Equal(DockLayout.Parse(host.DefaultLayout).ToString(), host.Layout.ToString());
        UiHost.Close(window, vm);
    });

    [Fact]
    public Task Window_placement_is_restored_and_brought_back_on_screen() => UiHost.Run(async () =>
    {
        var vm = new MainWindowViewModel();
        var window = new MainWindow { DataContext = vm };
        window.Show();
        window.Position = new PixelPoint(120, 90);
        window.Width = 1111;
        window.Height = 701;
        await UiHost.Settle(40);
        UiHost.Close(window, vm);
        LayoutStore.ReloadCurrent();

        window = new MainWindow { DataContext = vm = new MainWindowViewModel() };
        Assert.Equal((1111, 701), (window.Width, window.Height));
        Assert.Equal(new PixelPoint(120, 90), window.Position);
        window.Show();
        window.WindowState = WindowState.Maximized;
        await UiHost.Settle(40);
        UiHost.Close(window, vm);
        LayoutStore.ReloadCurrent();
        // 最大化時仍記得一般狀態的大小
        Assert.Equal(new WindowPlacement(120, 90, 1111, 701, true), LayoutStore.Current.Window);
        Assert.Equal(WindowState.Maximized, new MainWindow().WindowState);

        LayoutStore.Current.Window = new WindowPlacement(-9000, 4000, 1111, 701, false);
        window = new MainWindow();
        var screen = window.Screens.All.Single().WorkingArea;
        Assert.True(screen.Contains(window.Position), $"{window.Position} 不在 {screen} 內");
    });

    [Fact]
    public Task Sidebar_side_width_and_collapse_are_remembered() => UiHost.Run(async () =>
    {
        var (window, vm) = UiHost.OpenMainWindow();
        await UiHost.Settle();
        var handle = window.Descendants<StackPanel>().Single(s => s.Name == "SidebarHandle");
        await Drag(window, On(handle, window).Center, new Point(1100, 300));
        Assert.True(vm.IsSidebarRight);
        await UiHost.Settle(200);
        UiHost.Shot(window, "sidebar-right");

        var grip = On(window.Descendants<Border>().Single(b => b.Name == "SidebarGrip"), window).Center;
        await Drag(window, grip, grip - new Point(50, 0));
        Assert.Equal(274, vm.SidebarWidth, 1);
        await Drag(window, grip - new Point(50, 0), new Point(0, grip.Y));
        Assert.Equal(SidebarLayout.MaxWidth, vm.SidebarWidth);
        vm.ToggleSidebar();
        UiHost.Close(window, vm);
        LayoutStore.ReloadCurrent();

        (window, vm) = UiHost.OpenMainWindow();
        Assert.True(vm.IsSidebarRight && vm.IsSidebarCollapsed);
        // 視窗變窄時的自動收合不會蓋掉使用者的選擇
        vm.ToggleSidebar();
        window.Width = 920;
        await UiHost.Settle(40);
        Assert.True(vm.IsSidebarCollapsed);
        window.Width = 1300;
        await UiHost.Settle(40);
        Assert.False(vm.IsSidebarCollapsed);
        Assert.Equal(SidebarLayout.MaxWidth, vm.SidebarWidth);
        Assert.False(LayoutStore.Current.Sidebar.IsCollapsed);
        UiHost.Close(window, vm);
    });

    // ==================== 其他 ====================

    [Fact]
    public Task Practice_page_shows_only_the_list_until_a_problem_is_selected() => UiHost.Run(async () =>
    {
        var (window, vm) = UiHost.OpenMainWindow();
        await UiPages.GoTo(window, vm, "question");
        var host = window.CurrentDockHost!;
        Assert.Equal(new[] { "list", "problem" }, host.Panes.Where(p => p.IsVisible).Select(p => p.Id));
        Assert.Contains(window.Descendants<TextBlock>(), t => t.IsEffectivelyVisible && t.Text == LocalizationService.T("NoProblemsHint"));
        UiHost.Close(window, vm);
    });

    [Fact]
    public Task File_dialog_is_visible_even_when_the_editor_is_closed() => UiHost.Run(async () =>
    {
        var (window, vm, host) = await Open();
        var exam = Assert.IsType<ExamViewModel>(vm.CurrentView);
        host.SetPaneOpen("editor", false);
        exam.Workspace.AddFileCommand.Execute(null);
        await UiHost.Settle();
        var box = window.Descendants<TextBox>().Single(t => t.Name == "DialogNameBox");
        Assert.True(box.IsEffectivelyVisible && box.IsFocused);
        UiHost.Close(window, vm);
    });

    [Fact]
    public Task Every_theme_renders_tabs_and_the_drop_preview() => UiHost.Run(async () =>
    {
        foreach (var theme in ThemeService.All.Select(t => t.Key))
        {
            UiHost.ApplySettings(s => s.ThemeName = theme);
            var (window, vm, host) = await Open();
            host.MovePane("tests", host.Layout.Find("problem")!, DockZone.Center);
            await UiHost.Settle(40);
            await DragTab(window, host, "output", "problem", 0.5, 0.9, drop: false);
            UiHost.Shot(window, "theme-" + theme);
            host.ResetLayout();
            window.MouseUp(new Point(5, 5), MouseButton.Left);
            UiHost.Close(window, vm);
        }

        Assert.True(UiLogSink.Instance.Entries.Count == 0, string.Join("\n", UiLogSink.Instance.Entries.Distinct()));
    });
}
