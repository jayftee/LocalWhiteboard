using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>A straight line or arrow selected alone has a handle on each end, which drags that end anywhere.</summary>
public sealed class LineEndTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public LineEndTests() => _harness.Session.SetTool(SelectTool.Instance);

    public void Dispose() => _harness.Dispose();

    [Theory]
    [InlineData(ShapeKind.Line)]
    [InlineData(ShapeKind.Arrow)]
    public void Dragging_the_second_end_moves_it_to_the_pointer_and_leaves_the_first(ShapeKind kind)
    {
        var line = Selected(Line(kind, 100, 100, 300, 100));

        _harness.Drag((300, 100), (350, 220));

        AssertEnds((100, 100), (350, 220));
        Assert.Equal(line.Id, Single().Id);
        Assert.Equal(kind, Single().Kind);
    }

    [Fact]
    public void Dragging_the_first_end_of_a_diagonal_line_moves_it_and_leaves_the_second()
    {
        Selected(Line(ShapeKind.Line, 100, 100, 300, 250));

        _harness.Drag((100, 100), (80, 300));

        AssertEnds((80, 300), (300, 250));
    }

    [Fact]
    public void The_end_of_a_rotated_line_goes_anywhere_too_and_the_other_end_stays_where_it_appears()
    {
        var flat = Line(ShapeKind.Line, 100, 200, 300, 200);
        Selected((LineObject)flat.Rotated((200, 200), MathF.PI / 2));

        _harness.Drag((200, 300), (400, 320));

        AssertEnds((200, 100), (400, 320));
    }

    [Fact]
    public void The_end_keeps_the_distance_it_was_grabbed_at_instead_of_jumping_to_the_pointer()
    {
        Selected(Line(ShapeKind.Line, 100, 100, 300, 100));

        _harness.Drag((305, 104), (355, 224));

        AssertEnds((100, 100), (350, 220));
    }

    [Fact]
    public void With_snap_on_the_dragged_end_goes_to_the_grid()
    {
        Selected(Line(ShapeKind.Line, 100, 100, 300, 100));
        _harness.Session.ToggleSnap();

        _harness.Drag((300, 100), (347, 233));

        AssertEnds((100, 100), (360, 240));
    }

    [Fact]
    public void An_end_off_the_grid_dragged_back_to_where_it_was_stays_there_with_snap_on()
    {
        var line = Selected(Line(ShapeKind.Line, 100, 100, 310, 110));
        _harness.Session.ToggleSnap();

        _harness.Session.PointerPressed(Press.Mouse(310, 110));
        _harness.Session.PointerMoved(Press.Mouse(350, 220));
        _harness.Session.PointerMoved(Press.Mouse(310, 110));
        _harness.Session.PointerReleased(Press.Mouse(310, 110));

        Assert.Equal([line], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void Shift_holds_the_line_to_a_multiple_of_15_degrees_from_the_other_end()
    {
        Selected(Line(ShapeKind.Line, 100, 100, 300, 100));

        _harness.Drag((300, 100), (200, 205), Modifiers.Shift);

        var (_, end) = Single().Ends();
        var length = MathF.Sqrt((100f * 100f) + (105f * 105f));
        Near.Point((100 + (length * MathF.Sqrt(0.5f)), 100 + (length * MathF.Sqrt(0.5f))), end);
    }

    [Fact]
    public void A_drag_is_shown_while_dragging_and_is_one_undo_step()
    {
        var line = Selected(Line(ShapeKind.Line, 100, 100, 300, 100));

        _harness.Session.PointerPressed(Press.Mouse(300, 100));
        _harness.Session.PointerMoved(Press.Mouse(320, 150));
        _harness.Session.PointerMoved(Press.Mouse(350, 220));

        Assert.Equal((350f, 220f), Assert.IsType<LineObject>(Assert.Single(_harness.Session.ShownObjects)).Ends().End);
        Assert.Equal([line], _harness.Session.Board.Objects);

        _harness.Session.PointerReleased(Press.Mouse(350, 220));
        _harness.Session.Board.Undo();

        Assert.Equal([line], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void Escape_cancels_the_drag()
    {
        var line = Selected(Line(ShapeKind.Line, 100, 100, 300, 100));

        _harness.Session.PointerPressed(Press.Mouse(300, 100));
        _harness.Session.PointerMoved(Press.Mouse(350, 220));
        _harness.Session.KeyDown(new KeyInput(Key.Escape));
        _harness.Session.PointerReleased(Press.Mouse(350, 220));

        Assert.Equal([line], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void A_press_on_an_end_handle_without_a_drag_changes_nothing()
    {
        var line = Selected(Line(ShapeKind.Line, 100, 100, 300, 100));

        _harness.Click(303, 100);

        Assert.Equal([line], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void An_end_dropped_on_the_other_leaves_the_line_as_it_was_as_drawing_drops_a_line_that_short()
    {
        var line = Selected(Line(ShapeKind.Line, 100, 100, 300, 100));

        _harness.Drag((300, 100), (104, 100));

        Assert.Equal([line], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void The_end_stops_where_the_drawn_bounds_would_cross_the_workspace_edge()
    {
        _harness.Session.Viewport.Show(new Persistence.BoardView(-49_500, 300, 1f));
        Selected(Line(ShapeKind.Line, 49_800, 0, 49_900, 0));

        _harness.Session.PointerPressed(Press.Mouse(400, 300));
        _harness.Session.PointerMoved(Press.Mouse(450, 320));
        _harness.Session.PointerMoved(Press.Mouse(550, 320));
        _harness.Session.PointerReleased(Press.Mouse(550, 320));

        AssertEnds((49_800, 0), (49_950, 20));
    }

    [Fact]
    public void Over_an_end_handle_and_while_dragging_it_the_cursor_is_the_move_cursor()
    {
        Selected(Line(ShapeKind.Line, 100, 100, 300, 100));

        _harness.Session.PointerMoved(Press.Mouse(307, 100, PointerButtons.None));
        Assert.Equal(CursorKind.Move, _harness.Session.Cursor);

        _harness.Session.PointerPressed(Press.Mouse(307, 100));
        _harness.Session.PointerMoved(Press.Mouse(350, 220));
        Assert.Equal(CursorKind.Move, _harness.Session.Cursor);
    }

    private static LineObject Line(ShapeKind kind, float x1, float y1, float x2, float y2) =>
        new(kind, new ShapeCorners(x1, y1, x2, y2), new ShapeAppearance(TestColors.Red, 4f, Fill: false));

    private LineObject Selected(LineObject line)
    {
        _harness.SelectOnNewBoard(line);
        return line;
    }

    private LineObject Single() => Assert.IsType<LineObject>(Assert.Single(_harness.Session.Board.Objects));

    private void AssertEnds((float X, float Y) start, (float X, float Y) end)
    {
        var ends = Single().Ends();
        Near.Point(start, ends.Start);
        Near.Point(end, ends.End);
    }
}
