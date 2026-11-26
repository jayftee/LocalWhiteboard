using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Ruling;

/// <summary>
/// The ruler: a 900 × 68 bar over the board, with a round handle 20 units past its right end. Dragging its body moves it,
/// dragging the handle rotates it, and ink started near a long edge draws a straight line along it. Distances that decide
/// what a press hits are in screen pixels, so each is checked at two zooms.
/// </summary>
public sealed class RulerTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void The_ruler_is_off_at_first_and_R_turns_it_on_at_the_view_centre_upright()
    {
        Assert.False(_harness.Session.Ruler.IsOn);
        Assert.False(_harness.Session.PanelState.RulerChecked);

        Assert.True(_harness.Session.KeyDown(new KeyInput(Key.R)));

        Assert.True(_harness.Session.Ruler.IsOn);
        Assert.True(_harness.Session.PanelState.RulerChecked);
        Assert.Equal((400f, 300f), _harness.Session.Ruler.Middle);
        Assert.Equal(0f, _harness.Session.Ruler.Angle);
    }

    [Fact]
    public void Turned_off_and_on_again_it_comes_back_where_it_was_not_at_the_view_centre()
    {
        _harness.Session.ToggleRuler();
        _harness.Drag((400, 300), (450, 320));

        _harness.Session.KeyDown(new KeyInput(Key.R));
        Assert.False(_harness.Session.Ruler.IsOn);
        _harness.Session.Viewport.PanTo(-1000, -1000);
        _harness.Session.KeyDown(new KeyInput(Key.R));

        Assert.Equal((450f, 320f), _harness.Session.Ruler.Middle);
    }

    [Fact]
    public void Toggling_tells_the_panels_and_the_canvas()
    {
        _harness.ForgetEvents();

        _harness.Session.ToggleRuler();

        Assert.True(_harness.PanelChanges > 0);
        Assert.True(_harness.Redraws > 0);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    public void Dragging_the_body_moves_the_ruler_with_the_pointer_and_leaves_the_board_alone(float zoom)
    {
        TurnOnAt(zoom);
        var start = _harness.Session.Ruler.Middle;

        _harness.Drag(Screen(-300, 20), Add(Screen(-300, 20), (60, -40)));

        Near.Point((start.X + (60 / zoom), start.Y - (40 / zoom)), _harness.Session.Ruler.Middle);
        Assert.Empty(_harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    public void Dragging_the_handle_rotates_the_ruler_to_face_the_pointer(float zoom)
    {
        TurnOnAt(zoom);
        var middle = _harness.Session.Viewport.ToScreen(_harness.Session.Ruler.Middle);

        _harness.Drag(Screen(470, 0), (middle.X, middle.Y + 100));

        Near.Equal(MathF.PI / 2, _harness.Session.Ruler.Angle);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void A_ruler_that_is_moved_and_rotated_is_never_on_the_board()
    {
        TurnOnAt(1f);

        _harness.Drag((400, 300), (450, 350));
        _harness.Drag(Screen(470, 0), (450, 500));

        Assert.Empty(_harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    public void Shift_snaps_the_rotation_to_15_degrees(float zoom)
    {
        TurnOnAt(zoom);
        var middle = _harness.Session.Viewport.ToScreen(_harness.Session.Ruler.Middle);

        _harness.Drag(Screen(470, 0), (middle.X + 100, middle.Y + 110), Modifiers.Shift);

        Near.Equal(MathF.PI / 4, _harness.Session.Ruler.Angle);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    public void The_handle_reaches_13_screen_pixels_round_its_centre_at_any_zoom(float zoom)
    {
        TurnOnAt(zoom);
        var handle = Screen(470, 0);
        var start = _harness.Session.Ruler.Middle;

        _harness.Drag((handle.X, handle.Y - 13.5f), (handle.X - 200, handle.Y + 300));
        Assert.Equal(0f, _harness.Session.Ruler.Angle);
        Assert.Equal(start, _harness.Session.Ruler.Middle);

        _harness.Drag((handle.X, handle.Y - 12.5f), (handle.X - 200, handle.Y + 300));
        Assert.NotEqual(0f, _harness.Session.Ruler.Angle);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    public void Ink_started_near_a_long_edge_draws_a_straight_line_along_it_from_level_with_the_press(float zoom)
    {
        TurnOnAt(zoom);
        _harness.Session.SetTool(InkTool.Pen);

        Draw(Screen(-200, -34 + (5 / zoom)), Screen(100, -34 + (20 / zoom)), Screen(150, -34 - (30 / zoom)));

        var stroke = Assert.IsType<StrokeObject>(Assert.Single(_harness.Session.Board.Objects));
        Assert.Equal(2, stroke.Points.Count);
        Near.Point(Board(-200, -34), (stroke.Points[0].X, stroke.Points[0].Y));
        Near.Point(Board(150, -34), (stroke.Points[1].X, stroke.Points[1].Y));
    }

    [Theory]
    [InlineData(1f, -9.5f)]
    [InlineData(1f, 17.5f)]
    [InlineData(2f, -9.5f)]
    [InlineData(2f, 17.5f)]
    public void The_edge_strip_runs_from_10_screen_pixels_inside_to_18_outside_the_edge(float zoom, float pixelsPastTheEdge)
    {
        TurnOnAt(zoom);
        _harness.Session.SetTool(InkTool.Pencil);

        Draw(Screen(0, 34 + (pixelsPastTheEdge / zoom)), Screen(200, 34 + (pixelsPastTheEdge / zoom)));

        var stroke = Assert.IsType<StrokeObject>(Assert.Single(_harness.Session.Board.Objects));
        Near.Point(Board(0, 34), (stroke.Points[0].X, stroke.Points[0].Y));
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    public void Just_outside_the_edge_strip_ink_draws_freely(float zoom)
    {
        TurnOnAt(zoom);
        _harness.Session.SetTool(InkTool.Pen);
        var outside = Screen(0, 34 + (18.5f / zoom));

        Draw(outside, Add(outside, (50, 30)));

        var stroke = Assert.IsType<StrokeObject>(Assert.Single(_harness.Session.Board.Objects));
        Near.Point(_harness.Session.Viewport.ToBoard(outside), (stroke.Points[0].X, stroke.Points[0].Y));
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    public void Just_inside_the_edge_strip_the_press_moves_the_ruler(float zoom)
    {
        TurnOnAt(zoom);
        _harness.Session.SetTool(InkTool.Highlighter);
        var start = _harness.Session.Ruler.Middle;

        Draw(Screen(0, 34 - (10.5f / zoom)), Add(Screen(0, 34 - (10.5f / zoom)), (0, 40)));

        Assert.Empty(_harness.Session.Board.Objects);
        Near.Point((start.X, start.Y + (40 / zoom)), _harness.Session.Ruler.Middle);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    public void The_line_stops_at_the_rulers_ends_and_may_start_4_pixels_past_one(float zoom)
    {
        TurnOnAt(zoom);
        _harness.Session.SetTool(InkTool.Pen);

        Draw(Screen(450 + (3.9f / zoom), -34), Screen(-2000, -34));

        var stroke = Assert.IsType<StrokeObject>(Assert.Single(_harness.Session.Board.Objects));
        Near.Point(Board(450, -34), (stroke.Points[0].X, stroke.Points[0].Y));
        Near.Point(Board(-450, -34), (stroke.Points[1].X, stroke.Points[1].Y));
    }

    [Fact]
    public void A_rotated_ruler_draws_its_lines_along_its_rotated_edge()
    {
        TurnOnAt(1f);
        _harness.Drag(Screen(470, 0), (400, 500));
        _harness.Session.SetTool(InkTool.Pen);

        Draw(Screen(-100, 34), Screen(200, 60));

        var stroke = Assert.IsType<StrokeObject>(Assert.Single(_harness.Session.Board.Objects));
        Near.Point((400 - 34, 300 - 100), (stroke.Points[0].X, stroke.Points[0].Y));
        Near.Point((400 - 34, 300 + 200), (stroke.Points[1].X, stroke.Points[1].Y));
    }

    [Fact]
    public void A_ruled_line_has_the_tools_colour_and_width_and_ignores_pen_pressure()
    {
        TurnOnAt(1f);
        _harness.Session.SetTool(InkTool.Pen);
        _harness.Session.PanelCommands.SetWidth(6f);

        _harness.Session.PointerPressed(Press.Pen(100, 266) with { Pressure = 0.9f });
        _harness.Session.PointerMoved(Press.Pen(300, 266) with { Pressure = 0.2f });
        _harness.Session.PointerReleased(Press.Pen(300, 266));

        var stroke = Assert.IsType<StrokeObject>(Assert.Single(_harness.Session.Board.Objects));
        Assert.False(stroke.PressureSensitive);
        Assert.Equal(_harness.Session.Settings.InkColor, stroke.Color);
        Assert.Equal(6f * StrokeStyle.Multiplier(StrokeTool.Pen), stroke.Width);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    public void A_tap_on_the_edge_that_moves_2_screen_pixels_or_less_is_discarded(float zoom)
    {
        TurnOnAt(zoom);
        _harness.Session.SetTool(InkTool.Pen);

        Draw(Screen(0, -34), Add(Screen(0, -34), (2f, 0)));
        Assert.Empty(_harness.Session.Board.Objects);

        _harness.Click(Screen(0, -34).X, Screen(0, -34).Y);
        Assert.Empty(_harness.Session.Board.Objects);

        Draw(Screen(0, -34), Add(Screen(0, -34), (2.5f, 0)));
        Assert.Single(_harness.Session.Board.Objects);
    }

    [Fact]
    public void While_a_ruled_line_is_drawn_it_shows_as_the_object_being_made()
    {
        TurnOnAt(1f);
        _harness.Session.SetTool(InkTool.Pen);

        _harness.Session.PointerPressed(Press.Mouse(0, 266));
        _harness.Session.PointerMoved(Press.Mouse(100, 280));

        var live = Assert.IsType<StrokeObject>(_harness.Session.LiveObject);
        Near.Point((100, 266), (live.Points[1].X, live.Points[1].Y));
    }

    [Theory]
    [InlineData("Select")]
    [InlineData("Shape")]
    [InlineData("Lasso")]
    [InlineData("Text")]
    [InlineData("Note")]
    public void The_ruler_claims_the_press_before_the_tool(string tool)
    {
        _harness.Session.Board.Reset([Boxes.Filled(0, 0, 800, 600)], TestBoards.NoAssets);
        TurnOnAt(1f);
        _harness.Session.SetTool(ToolNames.Named(tool));

        _harness.Drag((100, 300), (100, 350));

        Assert.Equal((400f, 350f), _harness.Session.Ruler.Middle);
        Assert.Empty(_harness.Session.Selection);
        Assert.False(_harness.Session.TextEdit.IsOpen);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void Only_ink_tools_use_the_edge_strip_so_another_tool_outside_the_body_goes_to_the_tool()
    {
        TurnOnAt(1f);
        _harness.Session.SetTool(ShapeTool.Instance);

        _harness.Drag((100, 334 + 5), (300, 500));

        Assert.IsType<ShapeObject>(Assert.Single(_harness.Session.Board.Objects));
        Assert.Equal((400f, 300f), _harness.Session.Ruler.Middle);
    }

    [Fact]
    public void The_Hand_tool_pans_over_the_ruler()
    {
        TurnOnAt(1f);
        _harness.Session.SetTool(PanTool.Instance);

        _harness.Drag((100, 300), (100, 350));

        Assert.Equal((400f, 300f), _harness.Session.Ruler.Middle);
        Assert.Equal(50f, _harness.Session.Viewport.View.PanY);
    }

    [Fact]
    public void Space_and_the_middle_button_pan_over_the_ruler()
    {
        TurnOnAt(1f);
        _harness.Session.SetTool(SelectTool.Instance);

        _harness.Session.PointerPressed(Press.Mouse(100, 300, PointerButtons.Middle));
        _harness.Session.PointerMoved(Press.Mouse(100, 350, PointerButtons.Middle));
        _harness.Session.PointerReleased(Press.Mouse(100, 350, PointerButtons.Middle));

        Assert.Equal((400f, 300f), _harness.Session.Ruler.Middle);
        Assert.Equal(50f, _harness.Session.Viewport.View.PanY);
    }

    [Fact]
    public void The_eraser_erases_under_the_ruler()
    {
        _harness.Session.Board.Reset([Boxes.Filled(90, 290, 20, 20)], TestBoards.NoAssets);
        TurnOnAt(1f);
        _harness.Session.SetTool(EraserTool.Instance);

        _harness.Drag((100, 300), (100, 302));

        Assert.Empty(_harness.Session.Board.Objects);
        Assert.Equal((400f, 300f), _harness.Session.Ruler.Middle);
    }

    [Fact]
    public void The_pens_eraser_end_erases_under_the_ruler()
    {
        _harness.Session.Board.Reset([Boxes.Filled(90, 290, 20, 20)], TestBoards.NoAssets);
        TurnOnAt(1f);
        _harness.Session.SetTool(SelectTool.Instance);

        _harness.Session.PointerPressed(Press.Pen(100, 300) with { IsEraser = true });
        _harness.Session.PointerReleased(Press.Pen(100, 300) with { IsEraser = true });

        Assert.Empty(_harness.Session.Board.Objects);
        Assert.Equal((400f, 300f), _harness.Session.Ruler.Middle);
    }

    [Fact]
    public void With_the_ruler_off_presses_go_to_the_tool()
    {
        TurnOnAt(1f);
        _harness.Session.ToggleRuler();
        _harness.Session.SetTool(InkTool.Pen);

        Draw((0, 266), (100, 280), (200, 240));

        Assert.Equal(3, Assert.IsType<StrokeObject>(Assert.Single(_harness.Session.Board.Objects)).Points.Count);
    }

    [Theory]
    [InlineData("Select")]
    [InlineData("Pen")]
    [InlineData("Shape")]
    public void Over_the_body_the_cursor_is_the_move_cursor_and_over_the_handle_the_hand(string tool)
    {
        TurnOnAt(2f);
        _harness.Session.SetTool(ToolNames.Named(tool));

        Hover(Screen(0, 0));
        Assert.Equal(CursorKind.Move, _harness.Session.Cursor);
        Hover(Screen(470, 0));
        Assert.Equal(CursorKind.Hand, _harness.Session.Cursor);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    public void Over_the_edge_strip_an_ink_tool_keeps_its_own_cursor(float zoom)
    {
        TurnOnAt(zoom);
        _harness.Session.SetTool(InkTool.Pen);

        Hover(Screen(0, -34 + (9.5f / zoom)));

        Assert.Equal(CursorKind.Cross, _harness.Session.Cursor);
    }

    [Fact]
    public void Over_the_edge_strip_inside_the_bar_another_tool_shows_the_move_cursor()
    {
        TurnOnAt(1f);
        _harness.Session.SetTool(SelectTool.Instance);

        Hover(Screen(0, -30));

        Assert.Equal(CursorKind.Move, _harness.Session.Cursor);
    }

    [Theory]
    [InlineData("Hand", CursorKind.Hand)]
    [InlineData("Eraser", CursorKind.Cross)]
    public void The_Hand_tool_and_the_eraser_ignore_the_ruler_for_the_cursor(string tool, CursorKind expected)
    {
        TurnOnAt(1f);
        _harness.Session.SetTool(ToolNames.Named(tool));

        Hover(Screen(0, 0));

        Assert.Equal(expected, _harness.Session.Cursor);
    }

    [Fact]
    public void With_Space_held_the_cursor_over_the_ruler_is_the_pan_cursor()
    {
        TurnOnAt(1f);
        Hover(Screen(0, 0));

        _harness.Session.KeyDown(new KeyInput(Key.Space));

        Assert.Equal(CursorKind.Hand, _harness.Session.Cursor);
    }

    [Fact]
    public void With_the_ruler_off_it_does_not_change_the_cursor()
    {
        TurnOnAt(1f);
        _harness.Session.ToggleRuler();
        _harness.Session.SetTool(SelectTool.Instance);

        Hover(Screen(0, 0));

        Assert.Equal(CursorKind.Arrow, _harness.Session.Cursor);
    }

    [Fact]
    public void While_moving_the_ruler_the_cursor_is_the_move_cursor_and_while_rotating_it_the_hand()
    {
        TurnOnAt(1f);
        _harness.Session.SetTool(InkTool.Pen);

        _harness.Session.PointerPressed(Press.Mouse(Screen(0, 0).X, Screen(0, 0).Y));
        _harness.Session.PointerMoved(Press.Mouse(Screen(0, 0).X, 999));
        Assert.Equal(CursorKind.Move, _harness.Session.Cursor);
        _harness.Session.PointerReleased(Press.Mouse(Screen(0, 0).X, 999));

        _harness.Session.PointerPressed(Press.Mouse(Screen(470, 0).X, Screen(470, 0).Y));
        Assert.Equal(CursorKind.Hand, _harness.Session.Cursor);
    }

    private static (float X, float Y) Add((float X, float Y) point, (float X, float Y) offset) => (point.X + offset.X, point.Y + offset.Y);

    /// <summary>Zooms about the top-left corner of the canvas, then turns the ruler on for the first time, at the view centre.</summary>
    private void TurnOnAt(float zoom)
    {
        _harness.Session.Viewport.ZoomAt((0, 0), zoom);
        _harness.Session.ToggleRuler();
    }

    /// <summary>A point in the ruler's own frame (along it from its middle, and across it downwards) on the board.</summary>
    private (float X, float Y) Board(float along, float across)
    {
        var ruler = _harness.Session.Ruler;
        float cos = MathF.Cos(ruler.Angle), sin = MathF.Sin(ruler.Angle);
        return (ruler.Middle.X + (along * cos) - (across * sin), ruler.Middle.Y + (along * sin) + (across * cos));
    }

    private (float X, float Y) Screen(float along, float across) => _harness.Session.Viewport.ToScreen(Board(along, across));

    private void Draw(params (float X, float Y)[] points)
    {
        _harness.Session.PointerPressed(Press.Mouse(points[0].X, points[0].Y));
        foreach (var point in points.Skip(1))
        {
            _harness.Session.PointerMoved(Press.Mouse(point.X, point.Y));
        }

        _harness.Session.PointerReleased(Press.Mouse(points[^1].X, points[^1].Y));
    }

    private void Hover((float X, float Y) point) => _harness.Session.PointerMoved(Press.Mouse(point.X, point.Y, PointerButtons.None));
}
