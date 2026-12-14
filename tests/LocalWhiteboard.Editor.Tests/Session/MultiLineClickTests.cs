using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>A multi-line or multi-arrow drawn click by click: a click for the start and each node, until it is finished.</summary>
public sealed class MultiLineClickTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    /// <summary>When the window reports a double-click.</summary>
    public enum Report
    {
        BeforeTheSecondRelease,
        AfterTheSecondRelease,
    }

    public void Dispose() => _harness.Dispose();

    [Theory]
    [InlineData(ShapeKind.MultiLine)]
    [InlineData(ShapeKind.MultiArrow)]
    public void A_click_for_the_start_and_each_node_and_Enter_draw_it_as_one_undo_step(ShapeKind kind)
    {
        Draws(kind);
        _harness.Click(100, 100);
        _harness.Click(200, 100);
        _harness.Click(200, 200);
        Assert.Empty(_harness.Session.Board.Objects);

        Types(Key.Enter);

        var drawn = Single();
        Assert.Equal(kind, drawn.Kind);
        Assert.Equal([(100f, 100f), (200f, 100f), (200f, 200f)], drawn.Nodes);
        _harness.Session.Board.Undo();
        Assert.Empty(_harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void The_last_segment_follows_the_pointer_between_clicks()
    {
        Draws(ShapeKind.MultiArrow);
        _harness.Click(100, 100);
        _harness.Click(200, 100);

        Hover(250, 180);

        Assert.Equal([(100f, 100f), (200f, 100f), (250f, 180f)], Previewed().Nodes);
        Hover(300, 100);
        Assert.Equal([(100f, 100f), (200f, 100f), (300f, 100f)], Previewed().Nodes);
        _harness.Session.PointerExited();
        Assert.Equal([(100f, 100f), (200f, 100f)], Previewed().Nodes);
        Assert.Empty(_harness.Session.Board.Objects);
    }

    [Fact]
    public void The_segment_stays_under_the_pointer_when_the_view_moves()
    {
        Draws(ShapeKind.MultiLine);
        _harness.Click(100, 100);
        Hover(200, 100);

        _harness.Session.Viewport.Show(new BoardView(50, 0, 1));

        Assert.Equal((150f, 100f), Previewed().Nodes[^1]);
    }

    [Theory]
    [InlineData(Report.BeforeTheSecondRelease)]
    [InlineData(Report.AfterTheSecondRelease)]
    public void A_double_click_places_the_last_node_and_ends_the_line(Report report)
    {
        Draws(ShapeKind.MultiLine);
        _harness.Click(100, 100);
        _harness.Click(200, 100);

        DoubleClicks((200, 200), (202, 201), report);

        Assert.Equal([(100f, 100f), (200f, 100f), (200f, 200f)], Single().Nodes);
        Assert.Null(_harness.Session.Scene.LiveObject);
    }

    [Theory]
    [InlineData(Report.BeforeTheSecondRelease)]
    [InlineData(Report.AfterTheSecondRelease)]
    public void A_double_tap_whose_taps_are_a_little_apart_adds_no_stub(Report report)
    {
        Draws(ShapeKind.MultiLine);
        _harness.Click(100, 100);

        DoubleClicks((200, 100), (207, 106), report);

        Assert.Equal([(100f, 100f), (200f, 100f)], Single().Nodes);
    }

    [Theory]
    [InlineData(Report.BeforeTheSecondRelease)]
    [InlineData(Report.AfterTheSecondRelease)]
    public void A_double_click_on_empty_board_draws_nothing_and_leaves_nothing_under_way(Report report)
    {
        Draws(ShapeKind.MultiLine);

        DoubleClicks((200, 100), (200, 100), report);

        Assert.Empty(_harness.Session.Board.Objects);
        Assert.Null(_harness.Session.Scene.LiveObject);
    }

    [Theory]
    [InlineData(Report.BeforeTheSecondRelease)]
    [InlineData(Report.AfterTheSecondRelease)]
    public void A_double_click_on_an_anchor_ends_the_line_there_and_starts_no_other(Report report)
    {
        OnBoard(Box(300, 100, 400, 160));
        Draws(ShapeKind.MultiLine);
        _harness.Click(100, 130);

        DoubleClicks((300, 130), (300, 130), report);

        Assert.Equal(2, _harness.Session.Board.Objects.Count);
        Assert.Null(_harness.Session.Scene.LiveObject);
    }

    [Fact]
    public void A_click_on_the_node_just_placed_adds_none()
    {
        Draws(ShapeKind.MultiLine);
        _harness.Click(100, 100);
        _harness.Click(103, 100);
        _harness.Click(200, 100);
        _harness.Click(200, 103);

        Types(Key.Enter);

        Assert.Equal([(100f, 100f), (200f, 100f)], Single().Nodes);
    }

    [Fact]
    public void A_click_that_snaps_onto_an_anchor_attaches_the_end_and_ends_the_line()
    {
        var box = Box(300, 100, 400, 160);
        OnBoard(box);
        Draws(ShapeKind.MultiArrow);
        _harness.Click(100, 130);

        _harness.Click(296, 133);

        var drawn = Drawn();
        Assert.Equal([(100f, 130f), (300f, 130f)], drawn.Nodes);
        Assert.Null(drawn.From);
        Assert.Equal(new Attachment(box.Id, AnchorSide.Left), drawn.To);
        Assert.Null(_harness.Session.Scene.LiveObject);
    }

    [Fact]
    public void The_start_attaches_and_the_nodes_between_never_do()
    {
        var box = Box(100, 100, 200, 160);
        OnBoard(box);
        Draws(ShapeKind.MultiLine);
        _harness.Click(204, 127);
        _harness.Click(300, 130);
        _harness.Click(300, 300);

        Types(Key.Enter);

        var drawn = Drawn();
        Assert.Equal((200f, 130f), drawn.Nodes[0]);
        Assert.Equal(new Attachment(box.Id, AnchorSide.Right), drawn.From);
        Assert.Null(drawn.To);
    }

    [Fact]
    public void Anchors_show_between_clicks_while_the_pointer_is_within_reach()
    {
        var box = Box(300, 100, 400, 160);
        OnBoard(box);
        Draws(ShapeKind.MultiLine);
        _harness.Click(100, 130);

        Hover(200, 130);
        var far = _harness.Session.Scene.Anchors;
        Hover(295, 130);
        var on = _harness.Session.Scene.Anchors;

        Assert.Null(far);
        Assert.Equal(box.Anchors.Select(anchor => anchor.Position), on!.ShownAnchors);
        Assert.Equal([(300f, 130f)], on.HighlightedAnchors);
    }

    [Theory]
    [InlineData(Modifiers.Shift, 200, 100)]
    [InlineData(Modifiers.None, 200, 108)]
    public void Shift_holds_each_segment_to_a_multiple_of_15_degrees(Modifiers modifiers, float across, float down)
    {
        Draws(ShapeKind.MultiLine);
        _harness.Click(100, 100);

        _harness.Click(200, 108, modifiers);
        Hover(across + 6, 300, modifiers);

        var nodes = Previewed().Nodes;
        Near.Point((modifiers == Modifiers.None ? across : MathF.Sqrt((100f * 100f) + (8f * 8f)) + 100, down), nodes[1]);
        Assert.Equal(modifiers == Modifiers.None ? across + 6 : nodes[1].X, nodes[2].X, 0.001f);
    }

    [Fact]
    public void Shift_does_not_hold_a_segment_whose_far_end_is_on_an_anchor_even_from_an_attached_start()
    {
        OnBoard(Box(100, 100, 200, 160), Box(300, 110, 400, 170));
        Draws(ShapeKind.MultiLine);
        _harness.Click(200, 130);

        _harness.Click(300, 140, Modifiers.Shift);

        Assert.Equal([(200f, 130f), (300f, 140f)], Drawn().Nodes);
    }

    [Fact]
    public void Snap_to_grid_applies_to_the_start_the_nodes_and_the_free_end()
    {
        _harness.Session.ToggleSnap();
        Draws(ShapeKind.MultiLine);
        _harness.Click(92, 109);
        _harness.Click(209, 112);
        _harness.Click(214, 190);

        Types(Key.Enter);

        Assert.Equal([(80f, 120f), (200f, 120f), (200f, 200f)], Single().Nodes);
    }

    [Fact]
    public void A_drag_while_a_line_is_under_way_places_one_node_where_it_is_let_go()
    {
        Draws(ShapeKind.MultiLine);
        _harness.Click(100, 100);

        _harness.Drag((200, 100), (250, 150));
        Types(Key.Enter);

        Assert.Equal([(100f, 100f), (250f, 150f)], Single().Nodes);
    }

    [Fact]
    public void A_first_press_that_is_dragged_draws_a_single_segment_at_once()
    {
        Draws(ShapeKind.MultiLine);

        _harness.Drag((100, 100), (200, 100));

        Assert.Equal([(100f, 100f), (200f, 100f)], Single().Nodes);
        Assert.Null(_harness.Session.Scene.LiveObject);
    }

    [Fact]
    public void A_first_press_dragged_out_and_back_draws_nothing_and_starts_nothing()
    {
        Draws(ShapeKind.MultiLine);
        _harness.Session.PointerPressed(Press.Mouse(100, 100));
        _harness.Session.PointerMoved(Press.Mouse(200, 100));
        _harness.Session.PointerMoved(Press.Mouse(101, 100));

        _harness.Session.PointerReleased(Press.Mouse(101, 100));

        Assert.Empty(_harness.Session.Board.Objects);
        Assert.Null(_harness.Session.Scene.LiveObject);
    }

    [Theory]
    [InlineData(ShapeKind.Line)]
    [InlineData(ShapeKind.Arrow)]
    [InlineData(ShapeKind.Rectangle)]
    public void A_click_with_any_other_kind_starts_nothing(ShapeKind kind)
    {
        Draws(kind);

        _harness.Click(100, 100);

        Assert.Null(_harness.Session.Scene.LiveObject);
    }

    [Theory]
    [InlineData(PointerDevice.Pen)]
    [InlineData(PointerDevice.Touch)]
    public void A_pen_or_finger_tap_is_a_click(PointerDevice device)
    {
        Draws(ShapeKind.MultiLine);

        Taps(device, 100, 100);
        Taps(device, 200, 100);
        Types(Key.Enter);

        Assert.Equal([(100f, 100f), (200f, 100f)], Single().Nodes);
    }

    [Fact]
    public void A_pinch_between_taps_places_no_node_and_keeps_the_line()
    {
        Draws(ShapeKind.MultiLine);
        Taps(PointerDevice.Touch, 100, 100);

        _harness.Session.PointerPressed(Press.Touch(1, 300, 300));
        _harness.Session.PointerPressed(Press.Touch(2, 400, 300));
        _harness.Session.PointerReleased(Press.Touch(1, 300, 300));
        _harness.Session.PointerReleased(Press.Touch(2, 400, 300));

        Assert.Equal((100f, 100f), Previewed().Nodes[0]);
        Assert.Equal(2, Previewed().Nodes.Count);
    }

    [Theory]
    [InlineData(Modifiers.None)]
    [InlineData(Modifiers.Control)]
    public void Escape_drops_the_whole_line(Modifiers modifiers)
    {
        Draws(ShapeKind.MultiLine);
        _harness.Click(100, 100);
        _harness.Click(200, 100);

        Types(Key.Escape, modifiers);

        Assert.Null(_harness.Session.Scene.LiveObject);
        Types(Key.Enter);
        Assert.Empty(_harness.Session.Board.Objects);
    }

    [Fact]
    public void Escape_with_the_button_down_drops_the_line_and_the_release_places_nothing()
    {
        Draws(ShapeKind.MultiLine);
        _harness.Click(100, 100);
        _harness.Session.PointerPressed(Press.Mouse(200, 100));

        Types(Key.Escape);
        _harness.Session.PointerReleased(Press.Mouse(200, 100));

        Assert.Null(_harness.Session.Scene.LiveObject);
    }

    [Fact]
    public void Backspace_takes_back_the_last_node_placed_and_then_the_start()
    {
        Draws(ShapeKind.MultiLine);
        _harness.Click(100, 100);
        _harness.Click(200, 100);
        _harness.Click(200, 200);
        Hover(300, 300);

        Types(Key.Backspace);

        Assert.Equal([(100f, 100f), (200f, 100f), (300f, 300f)], Previewed().Nodes);
        Types(Key.Backspace);
        Types(Key.Backspace);
        Assert.Null(_harness.Session.Scene.LiveObject);
        Assert.Empty(_harness.Session.Board.Objects);
    }

    [Fact]
    public void A_click_where_a_node_was_taken_back_places_it_again()
    {
        Draws(ShapeKind.MultiLine);
        _harness.Click(100, 100);
        _harness.Click(200, 100);
        Types(Key.Backspace);

        _harness.Click(200, 100);
        Types(Key.Enter);

        Assert.Equal([(100f, 100f), (200f, 100f)], Single().Nodes);
    }

    [Fact]
    public void Changing_tool_ends_the_line_with_the_nodes_placed()
    {
        Draws(ShapeKind.MultiLine);
        _harness.Click(100, 100);
        _harness.Click(200, 100);
        Hover(300, 300);

        Types(Key.V);

        Assert.Equal([(100f, 100f), (200f, 100f)], Single().Nodes);
    }

    [Theory]
    [InlineData(ShapeKind.MultiArrow)]
    [InlineData(ShapeKind.Rectangle)]
    public void Changing_the_shape_kind_ends_the_line(ShapeKind next)
    {
        UnderWay();

        Draws(next);

        Assert.Equal(ShapeKind.MultiLine, Single().Kind);
    }

    [Fact]
    public void Choosing_the_shape_tool_or_the_same_kind_again_carries_on()
    {
        UnderWay();

        Draws(ShapeKind.MultiLine);
        Types(Key.S);

        Assert.Empty(_harness.Session.Board.Objects);
        Assert.NotNull(_harness.Session.Scene.LiveObject);
    }

    [Theory]
    [InlineData(Key.G)]
    [InlineData(Key.A, Modifiers.Control)]
    public void A_key_that_changes_the_board_ends_the_line_first(Key key, Modifiers modifiers = Modifiers.None)
    {
        UnderWay();

        Types(key, modifiers);

        Assert.Single(_harness.Session.Board.Objects);
    }

    [Fact]
    public void Undo_ends_the_line_and_takes_it_back()
    {
        UnderWay();

        Types(Key.Z, Modifiers.Control);

        Assert.Empty(_harness.Session.Board.Objects);
        _harness.Session.Board.Redo();
        Assert.Single(_harness.Session.Board.Objects);
    }

    [Fact]
    public void A_double_click_that_pans_neither_ends_the_line_nor_takes_a_node_out()
    {
        Draws(ShapeKind.MultiLine);
        _harness.Click(100, 100);
        _harness.Click(200, 100);
        _harness.Click(208, 100);
        Types(Key.Space);

        DoubleClicks((300, 300), (300, 300), Report.AfterTheSecondRelease);

        Assert.Empty(_harness.Session.Board.Objects);
        Assert.Equal(3, Previewed().Nodes.Count(node => node.X <= 208));
    }

    [Fact]
    public void Undo_with_only_the_start_placed_drops_it_and_undoes_nothing_else()
    {
        var box = Box(300, 300, 400, 360);
        _harness.Session.Board.Add(box);
        Draws(ShapeKind.MultiLine);
        _harness.Click(100, 100);

        Types(Key.Z, Modifiers.Control);

        Assert.Equal([box], _harness.Session.Board.Objects);
        Assert.Null(_harness.Session.Scene.LiveObject);
    }

    [Fact]
    public void Saving_ends_the_line_and_saves_it()
    {
        UnderWay();
        _harness.FileDialogs.SavePath = _harness.Folders.NewFile("saved", "Plan.localwhiteboard");

        Types(Key.S, Modifiers.Control);

        Assert.Single(_harness.Session.Board.Objects);
        Assert.False(_harness.Session.Document.IsDirty);
    }

    [Fact]
    public void Closing_counts_the_line_as_unsaved_work()
    {
        UnderWay();

        Assert.False(_harness.Session.Document.CanCloseWithoutAsking());

        Assert.Single(_harness.Session.Board.Objects);
    }

    [Fact]
    public void Pasting_ends_the_line_first()
    {
        UnderWay();
        _harness.Clipboard.Content = new ClipboardContent { Text = "Hello" };

        Types(Key.V, Modifiers.Control);

        Assert.IsType<MultiLineObject>(_harness.Session.Board.Objects[0]);
        Assert.Equal(2, _harness.Session.Board.Objects.Count);
    }

    [Fact]
    public void The_pens_eraser_end_ends_the_line_before_it_erases()
    {
        UnderWay();

        _harness.Session.PointerPressed(Press.Pen(500, 500) with { IsEraser = true });
        _harness.Session.PointerReleased(Press.Pen(500, 500) with { IsEraser = true });

        Assert.Single(_harness.Session.Board.Objects);
    }

    [Fact]
    public void Starting_a_line_clears_the_selection_so_no_key_acts_on_it()
    {
        Draws(ShapeKind.MultiLine);
        _harness.Clipboard.Content = new ClipboardContent { Text = "Hello" };
        Types(Key.V, Modifiers.Control);
        Assert.NotEmpty(_harness.Session.Selection);

        _harness.Click(100, 100);

        Assert.Empty(_harness.Session.Selection);
    }

    [Theory]
    [InlineData(1f, 4f, 0)]
    [InlineData(1f, 5f, 1)]
    [InlineData(0.5f, 4f, 0)]
    public void A_line_4_screen_pixels_long_or_less_is_not_kept(float zoom, float pixels, int kept)
    {
        _harness.Session.Viewport.Show(new BoardView(0, 0, zoom));
        Draws(ShapeKind.MultiLine);
        _harness.Click(100, 100);
        _harness.Click(100 + pixels, 100);

        Types(Key.Enter);

        Assert.Equal(kept, _harness.Session.Board.Objects.Count);
    }

    [Fact]
    public void It_holds_100_nodes_between_its_ends_and_refuses_one_more_with_a_notice()
    {
        Draws(ShapeKind.MultiLine);
        for (var node = 0; node < 102; node++)
        {
            _harness.Click(10 + (node * 7), 100);
        }

        Assert.Empty(_harness.Notifier.Notices);
        _harness.Click(750, 100);
        Types(Key.Enter);

        Assert.Equal(("This line has as many nodes as it can hold (100 between its ends).", NoticeSeverity.Warning), Assert.Single(_harness.Notifier.Notices));
        Assert.Equal(102, Single().Nodes.Count);
    }

    private static ShapeObject Box(float left, float top, float right, float bottom) =>
        new(ShapeKind.Rectangle, new ShapeCorners(left, top, right, bottom), new ShapeAppearance(TestColors.Red, 4f, Fill: false));

    private void OnBoard(params BoardObject[] boardObjects) => _harness.Session.Board.Reset(boardObjects, TestBoards.NoAssets);

    private void UnderWay()
    {
        Draws(ShapeKind.MultiLine);
        _harness.Click(100, 100);
        _harness.Click(200, 100);
    }

    private void Hover(float across, float down, Modifiers modifiers = Modifiers.None) =>
        _harness.Session.PointerMoved(Press.Mouse(across, down, PointerButtons.None) with { Modifiers = modifiers });

    private void Taps(PointerDevice device, float across, float down)
    {
        var tap = Press.Touch(0, across, down) with { Device = device };
        _harness.Session.PointerPressed(tap);
        _harness.Session.PointerReleased(tap);
    }

    /// <summary>Two clicks and the double-click the window reports, which may come before or after the second release.</summary>
    private void DoubleClicks((float X, float Y) first, (float X, float Y) second, Report report)
    {
        _harness.Click(first.X, first.Y);
        _harness.Session.PointerPressed(Press.Mouse(second.X, second.Y));
        if (report == Report.BeforeTheSecondRelease)
        {
            _harness.Session.DoubleClicked(second);
        }

        _harness.Session.PointerReleased(Press.Mouse(second.X, second.Y));
        if (report == Report.AfterTheSecondRelease)
        {
            _harness.Session.DoubleClicked(second);
        }
    }

    private MultiLineObject Previewed() => Assert.IsType<MultiLineObject>(_harness.Session.Scene.LiveObject);

    private MultiLineObject Drawn() => Assert.IsType<MultiLineObject>(_harness.Session.Board.Objects[^1]);

    private void Draws(ShapeKind kind) => _harness.Session.PanelCommands.SetShapeKind(kind);

    private void Types(Key key, Modifiers modifiers = Modifiers.None) => _harness.Session.KeyDown(new KeyInput(key, modifiers));

    private MultiLineObject Single() => Assert.IsType<MultiLineObject>(Assert.Single(_harness.Session.Board.Objects));
}
