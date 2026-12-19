using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Tests.Support;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>
/// A multi-line selected alone is reshaped: Alt+click on a segment adds a node, Ctrl+Alt+click on a node between the ends
/// removes it, and a drag on a node moves it, holding right angles or 15° with Shift.
/// </summary>
public sealed class MultiLineNodeTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Theory]
    [InlineData(ShapeKind.MultiLine)]
    [InlineData(ShapeKind.MultiArrow)]
    public void Alt_click_on_a_segment_adds_a_node_there_as_one_undo_step(ShapeKind kind)
    {
        var staircase = Selected(Staircase(kind));

        _harness.Click(150, 182, Modifiers.Alt);

        Assert.Equal([(100f, 100f), (100f, 180f), (150f, 182f), (200f, 180f), (300f, 300f)], Single().Nodes);
        Assert.Equal(staircase.Id, Single().Id);
        Assert.Equal([staircase.Id], _harness.Session.Selection);
        _harness.Session.Board.Undo();
        Assert.Equal([staircase], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Theory]
    [InlineData(103, 182)]
    [InlineData(100, 100)]
    [InlineData(303, 300)]
    public void Alt_click_on_a_node_or_an_end_adds_none(float across, float down)
    {
        var staircase = Selected(Staircase());

        _harness.Click(across, down, Modifiers.Alt);

        AssertUnchanged(staircase);
    }

    [Fact]
    public void Alt_click_on_a_multi_line_that_is_not_selected_only_selects_it()
    {
        var staircase = Selected(Staircase());
        _harness.Session.Selection.Clear();

        _harness.Click(150, 180, Modifiers.Alt);

        AssertUnchanged(staircase);
        Assert.Equal([staircase.Id], _harness.Session.Selection);
    }

    [Fact]
    public void Alt_click_on_one_of_two_selected_multi_lines_adds_none()
    {
        var other = new MultiLineObject(ShapeKind.MultiLine, new ShapeCorners(400, 100, 500, 100), [], new ShapeAppearance(TestColors.Red, 4f, Fill: false));
        var staircase = Staircase();
        _harness.SelectOnNewBoard(staircase, other);

        _harness.Click(150, 180, Modifiers.Alt);

        Assert.Equal([staircase, other], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Theory]
    [InlineData(Modifiers.Alt | Modifiers.Control)]
    [InlineData(Modifiers.Alt | Modifiers.Shift)]
    public void Alt_with_Ctrl_or_Shift_adds_none(Modifiers modifiers)
    {
        var staircase = Selected(Staircase());

        _harness.Click(150, 180, modifiers);

        AssertUnchanged(staircase);
    }

    [Fact]
    public void With_snap_on_a_new_node_goes_to_the_grid()
    {
        Selected(Staircase());
        _harness.Session.ToggleSnap();

        _harness.Click(150, 182, Modifiers.Alt);

        Assert.Equal((160f, 200f), Single().Nodes[2]);
    }

    [Fact]
    public void With_snap_on_a_click_that_would_put_a_node_on_the_one_beside_it_adds_none()
    {
        var bent = Selected(new MultiLineObject(ShapeKind.MultiLine, new ShapeCorners(80, 200, 320, 200), [(160, 200)], new ShapeAppearance(TestColors.Red, 4f, Fill: false)));
        _harness.Session.ToggleSnap();

        _harness.Click(175, 200, Modifiers.Alt);

        AssertUnchanged(bent);
        Assert.Equal([bent.Id], _harness.Session.Selection);
    }

    [Fact]
    public void The_hundredth_node_is_added_and_one_more_is_refused_with_a_notice()
    {
        Selected(WithNodesBetween(99));

        _harness.Click(595, 100, Modifiers.Alt);

        Assert.Equal(102, Single().Nodes.Count);
        Assert.Empty(_harness.Notifier.Notices);

        var full = Single();
        _harness.Click(650, 100, Modifiers.Alt);

        Assert.Equal([full], _harness.Session.Board.Objects);
        var (message, severity) = Assert.Single(_harness.Notifier.Notices);
        Assert.Equal("This line has as many nodes as it can hold (100 between its ends).", message);
        Assert.Equal(NoticeSeverity.Warning, severity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Dragging_a_node_moves_that_node_alone_as_one_undo_step(int node)
    {
        var staircase = Selected(Staircase());
        var (across, down) = staircase.Nodes[node];

        _harness.Drag((across, down), (across + 30, down - 20));

        (float X, float Y)[] expectedNodes = [.. staircase.Nodes];
        expectedNodes[node] = (across + 30, down - 20);
        Assert.Equal(expectedNodes, Single().Nodes);
        Assert.Equal(staircase.Id, Single().Id);
        _harness.Session.Board.Undo();
        Assert.Equal([staircase], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void A_dragged_node_keeps_the_distance_it_was_grabbed_at()
    {
        Selected(Staircase());

        _harness.Drag((205, 184), (255, 234));

        Assert.Equal((250f, 230f), Single().Nodes[2]);
    }

    [Fact]
    public void With_snap_on_the_dragged_node_goes_to_the_grid()
    {
        Selected(Staircase());
        _harness.Session.ToggleSnap();

        _harness.Drag((200, 180), (247, 233));

        Assert.Equal([(100f, 100f), (100f, 180f), (240f, 240f), (300f, 300f)], Single().Nodes);
    }

    [Fact]
    public void Alt_changes_nothing_about_a_drag_that_starts_on_a_node()
    {
        Selected(Staircase());

        _harness.Drag((200, 180), (250, 160), Modifiers.Alt);

        Assert.Equal([(100f, 100f), (100f, 180f), (250f, 160f), (300f, 300f)], Single().Nodes);
    }

    [Fact]
    public void The_path_is_shown_while_a_node_is_dragged_and_Escape_cancels()
    {
        var staircase = Selected(Staircase());

        _harness.Session.PointerPressed(Press.Mouse(200, 180));
        _harness.Session.PointerMoved(Press.Mouse(250, 160));

        var shown = Assert.IsType<MultiLineObject>(Assert.Single(_harness.Session.ShownObjects));
        Assert.Equal((250f, 160f), shown.Nodes[2]);
        Assert.Equal([staircase], _harness.Session.Board.Objects);

        _harness.Session.KeyDown(new KeyInput(Key.Escape));
        _harness.Session.PointerReleased(Press.Mouse(250, 160));

        AssertUnchanged(staircase);
    }

    [Fact]
    public void A_node_dragged_back_to_where_it_was_changes_nothing()
    {
        var staircase = Selected(Staircase());

        _harness.Session.PointerPressed(Press.Mouse(200, 180));
        _harness.Session.PointerMoved(Press.Mouse(250, 160));
        _harness.Session.PointerMoved(Press.Mouse(200, 180));
        _harness.Session.PointerReleased(Press.Mouse(200, 180));

        AssertUnchanged(staircase);
    }

    [Fact]
    public void An_end_dropped_on_the_other_of_a_single_segment_leaves_it_as_it_was()
    {
        var segment = Selected(new MultiLineObject(ShapeKind.MultiLine, new ShapeCorners(100, 100, 300, 100), [], new ShapeAppearance(TestColors.Red, 4f, Fill: false)));

        _harness.Drag((300, 100), (103, 100));

        AssertUnchanged(segment);
    }

    [Fact]
    public void A_node_stops_where_the_drawn_bounds_would_cross_the_workspace_edge()
    {
        _harness.Session.Viewport.Show(new Persistence.BoardView(-49_500, 300, 1f));
        Selected(new MultiLineObject(ShapeKind.MultiLine, new ShapeCorners(49_800, 0, 49_900, 0), [], new ShapeAppearance(TestColors.Red, 4f, Fill: false)));

        _harness.Session.PointerPressed(Press.Mouse(400, 300));
        _harness.Session.PointerMoved(Press.Mouse(450, 320));
        _harness.Session.PointerMoved(Press.Mouse(550, 320));
        _harness.Session.PointerReleased(Press.Mouse(550, 320));

        Assert.Equal([(49_800f, 0f), (49_950f, 20f)], Single().Nodes);
    }

    [Fact]
    public void Over_a_node_and_while_dragging_it_the_cursor_is_the_move_cursor()
    {
        Selected(Staircase());

        _harness.Session.PointerMoved(Press.Mouse(208, 180, PointerButtons.None));
        Assert.Equal(CursorKind.Move, _harness.Session.Cursor);

        _harness.Session.PointerPressed(Press.Mouse(208, 180));
        _harness.Session.PointerMoved(Press.Mouse(250, 160));
        Assert.Equal(CursorKind.Move, _harness.Session.Cursor);
    }

    [Fact]
    public async Task Added_and_moved_nodes_are_there_when_the_saved_board_opens_again()
    {
        Selected(Staircase());
        _harness.Click(150, 180, Modifiers.Alt);
        _harness.Drag((150, 180), (150, 140));
        _harness.FileDialogs.SavePath = _harness.Folders.NewFile("saved", "Plan.localwhiteboard");
        Assert.True(await _harness.Session.Document.SaveAsAsync());
        _harness.Session.Board.Reset([], TestBoards.NoAssets);

        Assert.True(_harness.Session.Document.OpenFileAsync(_harness.FileDialogs.SavePath).IsCompletedSuccessfully);

        Assert.Equal([(100f, 100f), (100f, 180f), (150f, 140f), (200f, 180f), (300f, 300f)], Single().Nodes);
    }

    [Fact]
    public void An_added_node_is_in_the_autosave()
    {
        Selected(Staircase());
        _harness.Click(150, 182, Modifiers.Alt);

        _harness.Clock.Advance(TimeSpan.FromMilliseconds(900));

        var autosaved = TestFolders.Read(_harness.Folders.Autosave.AutosavePath);
        Assert.Equal(5, Assert.IsType<MultiLineObject>(Assert.Single(autosaved.Objects)).Nodes.Count);
    }

    [Theory]
    [InlineData(ShapeKind.MultiLine)]
    [InlineData(ShapeKind.MultiArrow)]
    public void Ctrl_Alt_click_on_a_node_removes_it_as_one_undo_step(ShapeKind kind)
    {
        var staircase = Selected(Staircase(kind));

        _harness.Click(104, 183, Modifiers.Control | Modifiers.Alt);

        Assert.Equal([(100f, 100f), (200f, 180f), (300f, 300f)], Single().Nodes);
        Assert.Equal(staircase.Id, Single().Id);
        Assert.Equal([staircase.Id], _harness.Session.Selection);
        _harness.Session.Board.Undo();
        Assert.Equal([staircase], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Theory]
    [InlineData(100, 100)]
    [InlineData(300, 300)]
    [InlineData(150, 180)]
    public void Ctrl_Alt_click_on_an_end_or_a_segment_removes_nothing_and_keeps_it_selected(float across, float down)
    {
        var staircase = Selected(Staircase());

        _harness.Click(across, down, Modifiers.Control | Modifiers.Alt);

        AssertUnchanged(staircase);
        Assert.Equal([staircase.Id], _harness.Session.Selection);
    }

    [Fact]
    public void A_drag_that_starts_as_a_Ctrl_Alt_click_on_a_segment_neither_copies_nor_moves()
    {
        var staircase = Selected(Staircase());

        _harness.Drag((150, 180), (250, 260), Modifiers.Control | Modifiers.Alt);

        AssertUnchanged(staircase);
    }

    [Theory]
    [InlineData(100, 180)]
    [InlineData(100, 100)]
    [InlineData(150, 180)]
    public void Ctrl_Alt_click_on_a_multi_line_that_is_not_selected_only_selects_it(float across, float down)
    {
        var staircase = Selected(Staircase());
        _harness.Session.Selection.Clear();

        _harness.Click(across, down, Modifiers.Control | Modifiers.Alt);

        AssertUnchanged(staircase);
        Assert.Equal([staircase.Id], _harness.Session.Selection);
    }

    [Fact]
    public void Ctrl_Alt_click_on_a_node_of_one_of_two_selected_multi_lines_removes_nothing()
    {
        var other = new MultiLineObject(ShapeKind.MultiLine, new ShapeCorners(400, 100, 500, 100), [], new ShapeAppearance(TestColors.Red, 4f, Fill: false));
        var staircase = Staircase();
        _harness.SelectOnNewBoard(staircase, other);

        _harness.Click(100, 180, Modifiers.Control | Modifiers.Alt);

        Assert.Equal([staircase, other], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void Ctrl_Alt_click_keeps_a_node_without_which_there_would_be_nothing_to_see()
    {
        var loop = Selected(new MultiLineObject(ShapeKind.MultiLine, new ShapeCorners(100, 100, 100, 100), [(200, 100)], new ShapeAppearance(TestColors.Red, 4f, Fill: false)));

        _harness.Click(200, 100, Modifiers.Control | Modifiers.Alt);

        AssertUnchanged(loop);
    }

    [Fact]
    public void Ctrl_Alt_click_removes_a_node_from_a_full_line()
    {
        Selected(WithNodesBetween(100));

        _harness.Click(300, 100, Modifiers.Control | Modifiers.Alt);

        Assert.Equal(101, Single().Nodes.Count);
        Assert.Empty(_harness.Notifier.Notices);
    }

    [Fact]
    public void A_Shift_click_that_slips_by_a_pixel_does_not_throw_the_node_to_a_right_angle()
    {
        Selected(new MultiLineObject(ShapeKind.MultiLine, new ShapeCorners(100, 180, 300, 300), [(200, 200)], new ShapeAppearance(TestColors.Red, 4f, Fill: false)));

        _harness.Drag((200, 200), (201, 200), Modifiers.Shift);

        Assert.Equal((201f, 200f), Single().Nodes[1]);
    }

    [Theory]
    [InlineData(250, 160, 300, 180)]
    [InlineData(130, 260, 100, 300)]
    public void With_Shift_a_node_between_two_segments_goes_to_the_nearer_right_angle(float across, float down, float cornerX, float cornerY)
    {
        Selected(new MultiLineObject(ShapeKind.MultiLine, new ShapeCorners(100, 180, 300, 300), [(200, 200)], new ShapeAppearance(TestColors.Red, 4f, Fill: false)));

        _harness.Drag((200, 200), (across, down), Modifiers.Shift);

        Assert.Equal([(100f, 180f), (cornerX, cornerY), (300f, 300f)], Single().Nodes);
    }

    [Fact]
    public void With_Shift_a_node_between_two_level_neighbours_goes_where_the_pointer_is()
    {
        Selected(new MultiLineObject(ShapeKind.MultiLine, new ShapeCorners(100, 100, 300, 100), [(200, 100)], new ShapeAppearance(TestColors.Red, 4f, Fill: false)));

        _harness.Drag((200, 100), (220, 170), Modifiers.Shift);

        Assert.Equal((220f, 170f), Single().Nodes[1]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void With_Shift_an_end_node_holds_its_segment_to_a_multiple_of_15_degrees(int end)
    {
        var bent = Selected(new MultiLineObject(ShapeKind.MultiLine, new ShapeCorners(100, 100, 300, 100), [(200, 200)], new ShapeAppearance(TestColors.Red, 4f, Fill: false)));
        var (across, down) = bent.Nodes[end];

        _harness.Drag((across, down), (320, 207), Modifiers.Shift);

        var moved = Single().Nodes[end];
        var (acrossFrom, downFrom) = (moved.X - 200f, moved.Y - 200f);
        var degrees = MathF.Atan2(downFrom, acrossFrom) * 180f / MathF.PI;
        Assert.Equal(0f, degrees, 3);
        Assert.Equal(MathF.Sqrt((120f * 120f) + (7f * 7f)), acrossFrom, 3);
    }

    [Fact]
    public void Alt_click_and_Shift_drags_build_a_staircase_of_three_steps()
    {
        Selected(new MultiLineObject(ShapeKind.MultiLine, new ShapeCorners(100, 100, 400, 400), [], new ShapeAppearance(TestColors.Red, 4f, Fill: false)));

        _harness.Click(200, 200, Modifiers.Alt);
        _harness.Click(300, 300, Modifiers.Alt);
        _harness.Click(150, 150, Modifiers.Alt);
        _harness.Drag((150, 150), (190, 110), Modifiers.Shift);
        _harness.Click(250, 250, Modifiers.Alt);
        _harness.Drag((250, 250), (290, 210), Modifiers.Shift);
        _harness.Click(350, 350, Modifiers.Alt);
        _harness.Drag((350, 350), (390, 310), Modifiers.Shift);

        Assert.Equal(
            [(100f, 100f), (200f, 100f), (200f, 200f), (300f, 200f), (300f, 300f), (400f, 300f), (400f, 400f)],
            Single().Nodes);
    }

    [Theory]
    [InlineData(Modifiers.Shift)]
    [InlineData(Modifiers.Control)]
    public void Shift_click_and_Ctrl_click_on_a_node_change_nothing(Modifiers modifiers)
    {
        var staircase = Selected(Staircase());

        _harness.Click(100, 180, modifiers);

        AssertUnchanged(staircase);
    }

    /// <summary>A level path with this many nodes 4 apart from x 100, then one long last segment to x 700.</summary>
    private static MultiLineObject WithNodesBetween(int count) => new(
        ShapeKind.MultiLine,
        new ShapeCorners(100, 100, 700, 100),
        [.. Enumerable.Range(1, count).Select(step => (X: 100f + (4 * step), Y: 100f))],
        new ShapeAppearance(TestColors.Red, 4f, Fill: false));

    private static MultiLineObject Staircase(ShapeKind kind = ShapeKind.MultiLine) =>
        new(kind, new ShapeCorners(100, 100, 300, 300), [(100, 180), (200, 180)], new ShapeAppearance(TestColors.Red, 4f, Fill: false));

    private MultiLineObject Selected(MultiLineObject multiLine)
    {
        _harness.SelectOnNewBoard(multiLine);
        return multiLine;
    }

    private void AssertUnchanged(MultiLineObject multiLine)
    {
        Assert.Equal([multiLine], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    private MultiLineObject Single() => Assert.IsType<MultiLineObject>(Assert.Single(_harness.Session.Board.Objects));
}
