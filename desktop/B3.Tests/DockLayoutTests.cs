using Avalonia;
using B3.Docking;

namespace B3.Tests;

/// <summary>面板版面的資料模型與排列計算 (不需要畫面)</summary>
public class DockLayoutTests
{
    private const string Default = "h(5:v(3:problem,2:tests),7:v(5:h(3:files,8:editor),3:output))";
    private static readonly string[] AllPanes = { "problem", "tests", "files", "editor", "output" };

    private static DockLayout New(string text = Default) => DockLayout.Parse(text);

    private static DockArranger Arrange(DockLayout layout, double width = 1000, double height = 700, double min = 100) =>
        new(layout, _ => new Size(min, min), new Size(width, height));

    private static Rect Of(DockArranger arranger, DockLayout layout, string pane) => arranger.Groups[layout.Find(pane)!];

    [Theory]
    [InlineData("a")]
    [InlineData("a|!b|c@2_")]
    [InlineData(Default)]
    [InlineData("v(1:a_,2.5:h(1:b|c@1,1:!d))")]
    public void Text_format_round_trips(string text)
    {
        var once = New(text).ToString();
        Assert.Equal(once, New(once).ToString());
        Assert.Equal(New(text).Panes, New(once).Panes);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("h(")]
    [InlineData("h()")]
    [InlineData("h(1:a,1:b")]
    [InlineData("h(1:a,1:b))")]
    [InlineData("h(0:a,1:b)")]
    [InlineData("h(-1:a,1:b)")]
    [InlineData("h(NaN:a,1:b)")]
    [InlineData("h(1e999:a,1:b)")]
    [InlineData("h(99999999999:a,1:b)")]
    [InlineData("h(1:a,1:a)")]
    [InlineData("a|")]
    [InlineData("a@5")]
    [InlineData("a@99999999999999")]
    [InlineData("{\"root\":1}")]
    [InlineData("<script>")]
    public void Broken_text_is_rejected(string text) => Assert.Throws<FormatException>(() => New(text));

    [Fact]
    public void Extremely_nested_or_long_text_is_rejected_instead_of_overflowing_the_stack()
    {
        Assert.Throws<FormatException>(() => New(string.Concat(Enumerable.Repeat("h(1:", 900)) + "a"));
        Assert.Throws<FormatException>(() => New(new string('a', 100_000)));
    }

    [Theory]
    [InlineData(DockZone.Left, "h", 0)]
    [InlineData(DockZone.Right, "h", 1)]
    [InlineData(DockZone.Top, "v", 0)]
    [InlineData(DockZone.Bottom, "v", 1)]
    public void Moving_beside_a_pane_splits_it(DockZone zone, string direction, int index)
    {
        var layout = New("h(1:a,1:v(1:b,1:c))");
        Assert.True(layout.Move("a", layout.Find("b")!, zone));

        var split = layout.Find("a")!.Parent!;
        Assert.Equal(direction == "h", split.IsHorizontal);
        Assert.Equal(index, split.Children.IndexOf(layout.Find("a")!));
        Assert.Equal(new[] { "a", "b", "c" }, layout.Panes.Order());
    }

    [Fact]
    public void Merging_reordering_and_splitting_tabs()
    {
        var layout = New("h(1:a,1:b,1:c)");
        layout.Move("c", layout.Find("a")!, DockZone.Center);
        Assert.Equal(new[] { "a", "c" }, layout.Find("a")!.Panes);
        Assert.Equal("c", layout.ActivePane(layout.Find("a")!));

        layout.Move("c", layout.Find("a")!, DockZone.Center, 0);
        Assert.Equal(new[] { "c", "a" }, layout.Find("a")!.Panes);
        // 放回原位不算變更
        Assert.False(layout.Move("c", layout.Find("a")!, DockZone.Center, 0));
        Assert.False(layout.Move("c", layout.Find("a")!, DockZone.Center, 1));

        layout.Move("c", layout.Find("a")!, DockZone.Bottom);
        Assert.Equal(new[] { "a" }, layout.Find("a")!.Panes);
        Assert.False(layout.Find("c")!.Parent!.IsHorizontal);
        // 單獨的面板不能拆到自己旁邊
        Assert.False(layout.Move("c", layout.Find("c")!, DockZone.Left));
    }

    [Fact]
    public void Swapping_keeps_the_sizes_and_the_active_tabs()
    {
        var layout = New("h(1:a|x@1,3:b)");
        Assert.True(layout.Swap("x", "b"));
        Assert.Equal("h(25:a|b@1,75:x)", layout.ToString());
        Assert.False(layout.Swap("a", "a"));
        Assert.False(layout.Swap("a", "missing"));
    }

    [Theory]
    [InlineData(DockZone.Left)]
    [InlineData(DockZone.Right)]
    [InlineData(DockZone.Top)]
    [InlineData(DockZone.Bottom)]
    public void Moving_to_the_edge_spans_the_whole_side(DockZone zone)
    {
        var layout = New();
        Assert.True(layout.MoveToEdge("editor", zone));
        var bounds = Of(Arrange(layout), layout, "editor");
        Assert.Equal(zone is DockZone.Left or DockZone.Right ? 700 : 1000,
            zone is DockZone.Left or DockZone.Right ? bounds.Height : bounds.Width, 1);
        Assert.False(New("a").MoveToEdge("a", zone));
    }

    [Fact]
    public void Closed_panes_reopen_where_they_were()
    {
        var layout = New();
        var before = layout.ToString();
        layout.SetClosed("editor", true);
        layout.SetClosed("files", true);
        Assert.DoesNotContain(layout.Find("editor")!, Arrange(layout).Groups.Keys);

        var restored = New(layout.ToString());
        Assert.True(restored.IsClosed("editor"));
        restored.SetClosed("files", false);
        restored.SetClosed("editor", false);
        Assert.Equal(before, restored.ToString());
    }

    [Fact]
    public void Closing_the_active_tab_shows_another_tab()
    {
        var layout = New("h(1:a|b|c@1,1:d)");
        layout.SetClosed("b", true);
        Assert.Equal("a", layout.ActivePane(layout.Find("a")!));
        layout.SetClosed("b", false);
        Assert.Equal("b", layout.ActivePane(layout.Find("a")!));
    }

    [Fact]
    public void Something_is_always_expanded()
    {
        var layout = New("v(1:a,1:b,1:c)");
        DockGroup G(string p) => layout.Find(p)!;
        layout.SetCollapsed(G("a"), true);
        layout.SetCollapsed(G("b"), true);
        Assert.False(layout.CanCollapse(G("c")));
        layout.SetCollapsed(G("c"), true);
        Assert.False(layout.IsCollapsed(G("c")));

        // 檔案裡全部標記為收合，或唯一展開的被關閉：仍有一個會展開
        var allCollapsed = New("v(1:a_,1:b_,1:c_)");
        Assert.Equal("c", Assert.Single(allCollapsed.Groups, g => !allCollapsed.IsCollapsed(g)).Active);
        layout.SetClosed("c", true);
        Assert.True(layout.IsCollapsed(G("a")));
        Assert.False(layout.IsCollapsed(G("b")));

        // 展開另一個時，被迫展開的那個維持展開，不會突然縮起來
        layout.SetCollapsed(G("a"), false);
        Assert.False(layout.IsCollapsed(G("a")));
        Assert.False(layout.IsCollapsed(G("b")));
    }

    [Fact]
    public void Unavailable_panes_are_hidden_but_not_saved()
    {
        var layout = New();
        var text = layout.ToString();
        layout.SetAvailable("editor", false);
        Assert.False(layout.IsShown("editor"));
        Assert.Equal(text, layout.ToString());
    }

    [Theory]
    [InlineData("h(1:problem,1:gone)")]
    [InlineData("problem|gone|editor@1")]
    [InlineData("h(1:v(1:old1,1:old2),1:v(1:editor,1:output))")]
    [InlineData("h(1:old1,1:old2)")]
    [InlineData("!old")]
    public void Panes_added_or_removed_by_a_new_version_are_reconciled(string saved)
    {
        var layout = New(saved);
        layout.Reconcile(New());
        Assert.Equal(AllPanes.Order(), layout.Panes.Order());
        Assert.All(AllPanes, p => Assert.False(layout.IsClosed(p)));
        Assert.Equal(5, layout.Groups.Sum(g => g.Panes.Count));
        Assert.Equal(layout.ToString(), New(layout.ToString()).ToString());
    }

    [Fact]
    public void A_new_pane_appears_next_to_its_default_neighbor()
    {
        var layout = New("h(1:editor,1:problem)");
        layout.Reconcile(New("h(1:problem,1:v(1:editor,1:output))"));
        Assert.Equal("h(50:v(60:editor,40:output),50:problem)", layout.ToString());
    }

    // ==================== 排列 ====================

    [Fact]
    public void Groups_fill_the_area_without_overlapping()
    {
        var layout = New();
        var rects = Arrange(layout).Groups.Values.ToList();
        for (var i = 0; i < rects.Count; i++)
        {
            Assert.True(new Rect(0, 0, 1000, 700).Contains(rects[i]), rects[i].ToString());
            Assert.All(rects.Skip(i + 1), r => Assert.False(r.Intersects(rects[i])));
        }

        Assert.Equal(1000, rects.Max(r => r.Right), 3);
        Assert.Equal(700, rects.Max(r => r.Bottom), 3);
    }

    [Theory]
    [InlineData(-5000)]
    [InlineData(-37)]
    [InlineData(80)]
    [InlineData(5000)]
    public void Dragging_a_splitter_never_goes_below_the_minimum(double delta)
    {
        var layout = New("h(1:a,1:b,1:c)");
        var before = Arrange(layout);
        before.Resize(before.Gaps[0], delta);
        var after = Arrange(layout);
        Assert.All(after.Groups.Values, r => Assert.True(r.Width >= 99.9, r.ToString()));
        // 第三個面板不受影響
        Assert.Equal(Of(before, layout, "c").Width, Of(after, layout, "c").Width, 1);
        var expected = Math.Clamp(Of(before, layout, "a").Width + delta, 100, Of(before, layout, "c").X - 24 - 100);
        Assert.Equal(expected, Of(after, layout, "a").Width, 1);
    }

    [Theory]
    [InlineData(300, 200)]
    [InlineData(40, 40)]
    [InlineData(0, 0)]
    public void A_window_smaller_than_the_minimums_shrinks_every_pane_together(double width, double height)
    {
        var layout = New();
        var arranger = Arrange(layout, width, height);
        Assert.Equal(5, arranger.Groups.Count);
        Assert.All(arranger.Groups.Values, r => Assert.True(r.Width >= 0 && r.Height >= 0 && double.IsFinite(r.X + r.Y)));
    }

    [Fact]
    public void Collapsed_groups_take_only_a_header_and_give_the_rest_away()
    {
        var layout = New("v(1:a,1:b_,1:c)");
        var arranger = Arrange(layout);
        Assert.Equal(DockArranger.HeaderSize, Of(arranger, layout, "b").Height);
        Assert.Equal(700, Of(arranger, layout, "a").Height * 2 + DockArranger.HeaderSize + DockArranger.Gap * 2, 1);
        // 兩條分隔線都調整 a 與 c
        Assert.All(arranger.Gaps, g => Assert.Equal(("a", "c"), (((DockGroup)g.Before).Panes[0], ((DockGroup)g.After).Panes[0])));
    }

    [Theory]
    [InlineData(20261229)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void Random_operations_never_lose_a_pane(int seed)
    {
        var random = new Random(seed);
        var layout = New();
        for (var i = 0; i < 4000; i++)
        {
            var pane = AllPanes[random.Next(5)];
            var other = AllPanes[random.Next(5)];
            var zone = (DockZone)random.Next(5);
            switch (random.Next(7))
            {
                case 0: layout.MoveToEdge(pane, zone); break;
                case 1: layout.Swap(pane, other); break;
                case 2: layout.SetClosed(pane, random.Next(2) == 0); break;
                case 3: layout.SetCollapsed(layout.Find(pane)!, random.Next(2) == 0); break;
                case 4:
                    var arranger = Arrange(layout);
                    if (arranger.Gaps.Count > 0)
                    {
                        arranger.Resize(arranger.Gaps[random.Next(arranger.Gaps.Count)], random.Next(-400, 400));
                    }
                    break;
                default: layout.Move(pane, layout.Find(other)!, zone, random.Next(-1, 4)); break;
            }

            Assert.Equal(AllPanes.Order(), layout.Panes.Order());
            var text = layout.ToString();
            Assert.Equal(text, New(text).ToString());
            layout = i % 100 == 0 ? New(text) : layout;
            Assert.Equal(layout.Groups.Count(layout.IsShown), Arrange(layout).Groups.Count);
            if (layout.Groups.Any(layout.IsShown))
            {
                Assert.Contains(layout.Groups, g => layout.IsShown(g) && !layout.IsCollapsed(g));
            }
        }
    }
}
