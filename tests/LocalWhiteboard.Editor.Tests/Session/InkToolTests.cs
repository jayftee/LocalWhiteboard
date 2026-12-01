using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>The pen, pencil and highlighter: a drag draws a stroke, which is added to the board on release.</summary>
public sealed class InkToolTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public InkToolTests() => _harness.Session.SetTool(InkTool.Pen);

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void A_new_session_starts_on_the_Pen_with_the_drawing_cursor()
    {
        using var harness = new SessionHarness();

        Assert.Same(InkTool.Pen, harness.Session.ActiveTool);
        Assert.Equal(CursorKind.Cross, harness.Session.Cursor);
    }

    [Fact]
    public void Escape_while_drawing_does_not_throw_the_stroke_away()
    {
        _harness.Session.PointerPressed(Press.Mouse(10, 10));
        _harness.Session.PointerMoved(Press.Mouse(30, 15));
        _harness.Session.KeyDown(new KeyInput(Key.Escape));
        _harness.Session.PointerReleased(Press.Mouse(30, 15));

        Assert.Single(_harness.Session.Board.Objects);
    }

    [Fact]
    public void A_drag_adds_one_stroke_through_the_points_on_release_as_one_undo_step()
    {
        _harness.Session.PointerPressed(Press.Mouse(10, 10));
        _harness.Session.PointerMoved(Press.Mouse(20, 10));
        _harness.Session.PointerMoved(Press.Mouse(30, 15));
        Assert.Empty(_harness.Session.Board.Objects);

        _harness.Session.PointerReleased(Press.Mouse(30, 15));

        var stroke = Assert.IsType<StrokeObject>(Assert.Single(_harness.Session.Board.Objects));
        Assert.Equal([(10f, 10f), (20f, 10f), (30f, 15f)], stroke.Points.Select(point => (point.X, point.Y)));
        Assert.Equal(StrokeTool.Pen, stroke.Tool);
        _harness.Session.Board.Undo();
        Assert.Empty(_harness.Session.Board.Objects);
    }

    [Theory]
    [InlineData(StrokeTool.Pen, 10f)]
    [InlineData(StrokeTool.Pencil, 6f)]
    [InlineData(StrokeTool.Highlighter, 35f)]
    public void The_width_is_the_slider_value_times_the_tools_multiplier(StrokeTool kind, float width)
    {
        _harness.Session.PanelCommands.SetWidth(10f);
        _harness.Session.SetTool(ToolOf(kind));

        var stroke = DrawLine();

        Assert.Equal(kind, stroke.Tool);
        Assert.Equal(width, stroke.Width, 0.0001f);
    }

    [Theory]
    [InlineData(StrokeTool.Pen)]
    [InlineData(StrokeTool.Pencil)]
    public void The_pen_and_pencil_share_the_ink_colour(StrokeTool kind)
    {
        _harness.Session.PanelCommands.SetColor(TestColor.Red);
        _harness.Session.SetTool(ToolOf(kind));

        Assert.Equal(TestColor.Red, DrawLine().Color);
    }

    [Fact]
    public void The_highlighter_draws_in_its_own_colour_which_starts_yellow()
    {
        _harness.Session.PanelCommands.SetColor(TestColor.Red);
        _harness.Session.SetTool(InkTool.Highlighter);

        Assert.Equal(Rgb.Parse("#ffe14d"), DrawLine().Color);
    }

    [Fact]
    public void A_real_pen_with_the_Pen_tool_draws_a_stroke_whose_width_follows_pressure()
    {
        _harness.Session.PointerPressed(Press.Pen(10, 10) with { Pressure = 0.2f });
        _harness.Session.PointerMoved(Press.Pen(50, 10) with { Pressure = 0.9f });
        _harness.Session.PointerReleased(Press.Pen(50, 10));

        var stroke = Assert.IsType<StrokeObject>(Assert.Single(_harness.Session.Board.Objects));
        Assert.True(stroke.PressureSensitive);
        Assert.Equal([0.2f, 0.9f], stroke.Points.Select(point => point.Pressure));
    }

    [Theory]
    [InlineData(StrokeTool.Pencil)]
    [InlineData(StrokeTool.Highlighter)]
    public void A_real_pen_with_another_ink_tool_draws_a_stroke_of_constant_width(StrokeTool kind)
    {
        _harness.Session.SetTool(ToolOf(kind));
        _harness.Session.PointerPressed(Press.Pen(10, 10));
        _harness.Session.PointerMoved(Press.Pen(50, 10));
        _harness.Session.PointerReleased(Press.Pen(50, 10));

        Assert.False(Assert.IsType<StrokeObject>(Assert.Single(_harness.Session.Board.Objects)).PressureSensitive);
    }

    [Fact]
    public void A_mouse_or_finger_with_the_Pen_tool_draws_a_stroke_of_constant_width()
    {
        Assert.False(DrawLine().PressureSensitive);

        _harness.Session.PointerPressed(Press.Touch(1, 10, 10));
        _harness.Session.PointerMoved(Press.Touch(1, 50, 10));
        _harness.Session.PointerReleased(Press.Touch(1, 50, 10));

        Assert.False(Assert.IsType<StrokeObject>(_harness.Session.Board.Objects[^1]).PressureSensitive);
    }

    [Fact]
    public void Every_sample_since_the_last_move_is_added_oldest_first()
    {
        _harness.Session.PointerPressed(Press.Mouse(10, 10));
        _harness.Session.PointerMoved(MoveThrough((20, 10), (30, 20), (40, 20)));
        _harness.Session.PointerReleased(Press.Mouse(40, 20));

        var stroke = Assert.IsType<StrokeObject>(Assert.Single(_harness.Session.Board.Objects));
        Assert.Equal([(10f, 10f), (20f, 10f), (30f, 20f), (40f, 20f)], stroke.Points.Select(point => (point.X, point.Y)));
    }

    [Fact]
    public void A_sample_closer_than_0_8_screen_pixels_to_the_last_point_is_skipped_at_any_zoom()
    {
        _harness.Session.Viewport.Show(new BoardView(0, 0, 2));

        _harness.Session.PointerPressed(Press.Mouse(10, 10));
        _harness.Session.PointerMoved(MoveThrough((10.5f, 10), (10.7f, 10), (11, 10), (11.7f, 10)));
        _harness.Session.PointerReleased(Press.Mouse(11.7f, 10));

        var stroke = Assert.IsType<StrokeObject>(Assert.Single(_harness.Session.Board.Objects));
        Assert.Equal([5f, 5.5f], stroke.Points.Select(point => point.X));
    }

    [Fact]
    public void Holding_Shift_draws_a_straight_line_from_the_start_point()
    {
        _harness.Session.PointerPressed(Press.Mouse(10, 10));
        _harness.Session.PointerMoved(MoveThrough((20, 30), (40, 35)));
        _harness.Session.PointerMoved(MoveThrough((60, 20), (70, 10)) with { Modifiers = Modifiers.Shift });
        _harness.Session.PointerReleased(Press.Mouse(70, 10));

        var stroke = Assert.IsType<StrokeObject>(Assert.Single(_harness.Session.Board.Objects));
        Assert.Equal([(10f, 10f), (70f, 10f)], stroke.Points.Select(point => (point.X, point.Y)));
    }

    [Fact]
    public void A_stroke_stops_growing_at_its_point_limit_with_a_notice()
    {
        var positions = Enumerable.Range(1, BoardLimits.MaxPointsPerStroke - 1).Select(step => (X: (float)step, Y: 0f)).ToArray();

        _harness.Session.PointerPressed(Press.Mouse(0, 0));
        _harness.Session.PointerMoved(MoveThrough(positions));
        Assert.Empty(_harness.Notifier.Notices);
        _harness.Session.PointerMoved(MoveThrough((positions[^1].X + 5, 0)));
        _harness.Session.PointerReleased(Press.Mouse(positions[^1].X + 5, 0));

        var stroke = Assert.IsType<StrokeObject>(Assert.Single(_harness.Session.Board.Objects));
        Assert.Equal(BoardLimits.MaxPointsPerStroke, stroke.Points.Count);
        Assert.Equal(BoardLimits.MaxPointsPerStroke - 1f, stroke.Points[^1].X);
        var (message, severity) = _harness.Notifier.Notices[^1];
        Assert.Equal("This stroke has reached its maximum length. Lift the pen and start a new one.", message);
        Assert.Equal(NoticeSeverity.Warning, severity);
    }

    [Fact]
    public void A_stroke_the_full_board_refuses_is_dropped_with_the_limit_notice()
    {
        var dot = new StrokeObject(new StrokeAppearance(StrokeTool.Pen, TestColor.Red, 4, false), [new PenPoint(0, 0, 0.5f)]);
        _harness.Session.Board.Reset([.. Enumerable.Repeat(dot, BoardLimits.MaxObjects)], new Dictionary<string, byte[]>());

        DrawLineWithoutChecking();

        Assert.Equal(BoardLimits.MaxObjects, _harness.Session.Board.Objects.Count);
        var (message, severity) = Assert.Single(_harness.Notifier.Notices);
        Assert.StartsWith("This board is full", message, StringComparison.Ordinal);
        Assert.Equal(NoticeSeverity.Warning, severity);
    }

    [Fact]
    public void The_stroke_so_far_is_shown_while_drawing_and_no_longer_once_it_is_on_the_board()
    {
        Assert.Null(_harness.Session.LiveObject);
        _harness.Session.PointerPressed(Press.Mouse(10, 10));
        _harness.Session.PointerMoved(Press.Mouse(50, 10));

        var live = Assert.IsType<StrokeObject>(_harness.Session.LiveObject);
        Assert.Equal([10f, 50f], live.Points.Select(point => point.X));

        _harness.Session.PointerReleased(Press.Mouse(50, 10));
        Assert.Null(_harness.Session.LiveObject);
    }

    [Fact]
    public void A_canceled_drag_adds_nothing()
    {
        _harness.Session.PointerPressed(Press.Mouse(10, 10));
        _harness.Session.PointerMoved(Press.Mouse(50, 10));
        _harness.Session.PointerCanceled(Press.Mouse(50, 10));

        Assert.Empty(_harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    private static PointerInput MoveThrough(params (float X, float Y)[] positions) =>
        Press.Mouse(positions[^1].X, positions[^1].Y) with
        {
            Samples = [.. positions.Select(position => new PointerSample(position, 0.5f))],
        };

    private static InkTool ToolOf(StrokeTool kind) => kind switch
    {
        StrokeTool.Pencil => InkTool.Pencil,
        StrokeTool.Highlighter => InkTool.Highlighter,
        _ => InkTool.Pen,
    };

    private StrokeObject DrawLine()
    {
        DrawLineWithoutChecking();
        return Assert.IsType<StrokeObject>(_harness.Session.Board.Objects[^1]);
    }

    private void DrawLineWithoutChecking()
    {
        _harness.Session.PointerPressed(Press.Mouse(10, 10));
        _harness.Session.PointerMoved(Press.Mouse(50, 10));
        _harness.Session.PointerReleased(Press.Mouse(50, 10));
    }

    private static class TestColor
    {
        public static readonly Rgb Red = new(0xe0, 0x31, 0x31);
    }
}
