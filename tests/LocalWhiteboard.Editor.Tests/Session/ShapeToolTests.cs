using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>The Shape tool: a drag from corner to corner (or end to end) draws a shape, added to the board on release.</summary>
public sealed class ShapeToolTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public ShapeToolTests() => _harness.Session.SetTool(ShapeTool.Instance);

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void A_drag_adds_a_rectangle_from_the_press_to_the_pointer_on_release_as_one_undo_step()
    {
        _harness.Session.PointerPressed(Press.Mouse(10, 20));
        _harness.Session.PointerMoved(Press.Mouse(60, 90));
        Assert.Empty(_harness.Session.Board.Objects);

        _harness.Session.PointerReleased(Press.Mouse(60, 90));

        var shape = Assert.IsAssignableFrom<SpanObject>(Assert.Single(_harness.Session.Board.Objects));
        Assert.Equal(ShapeKind.Rectangle, shape.Kind);
        Assert.Equal(new ShapeCorners(10, 20, 60, 90), shape.Corners);
        _harness.Session.Board.Undo();
        Assert.Empty(_harness.Session.Board.Objects);
    }

    [Theory]
    [InlineData(ShapeKind.Rectangle)]
    [InlineData(ShapeKind.Ellipse)]
    [InlineData(ShapeKind.Triangle)]
    [InlineData(ShapeKind.Diamond)]
    [InlineData(ShapeKind.Line)]
    [InlineData(ShapeKind.Arrow)]
    public void Every_kind_is_drawn_corner_to_corner_in_the_settings_kind(ShapeKind kind)
    {
        _harness.Session.PanelCommands.SetShapeKind(kind);

        var shape = Drag((100, 100), (180, 140));

        Assert.Equal(kind, shape.Kind);
        Assert.Equal(new ShapeCorners(100, 100, 180, 140), shape.Corners);
    }

    [Fact]
    public void The_colour_width_and_fill_come_from_the_settings()
    {
        _harness.Session.PanelCommands.SetColor(new Rgb(0xe0, 0x31, 0x31));
        _harness.Session.PanelCommands.SetWidth(12f);
        _harness.Session.PanelCommands.Fill();

        var shape = Drag((100, 100), (180, 140));

        Assert.Equal(new ShapeAppearance(new Rgb(0xe0, 0x31, 0x31), 12f, Fill: true), shape.Appearance);
    }

    [Fact]
    public void A_new_session_draws_unfilled_rectangles()
    {
        var shape = Drag((100, 100), (180, 140));

        Assert.Equal(ShapeKind.Rectangle, shape.Kind);
        Assert.False(shape.Fill);
    }

    [Theory]
    [InlineData(ShapeKind.Rectangle, 3f, 0f)]
    [InlineData(ShapeKind.Rectangle, 0f, 4f)]
    [InlineData(ShapeKind.Line, 0f, 4f)]
    [InlineData(ShapeKind.Ellipse, 2f, 2f)]
    public void A_shape_no_longer_than_4_screen_pixels_corner_to_corner_is_dropped(ShapeKind kind, float across, float down)
    {
        _harness.Session.PanelCommands.SetShapeKind(kind);

        DragWithoutChecking((100, 100), (100 + across, 100 + down));

        Assert.Empty(_harness.Session.Board.Objects);
    }

    [Fact]
    public void A_shape_just_over_4_screen_pixels_corner_to_corner_is_kept() =>
        Assert.Equal(new ShapeCorners(100, 100, 100, 105), Drag((100, 100), (100, 105)).Corners);

    [Fact]
    public void A_press_and_release_without_a_move_adds_nothing()
    {
        _harness.Session.PointerPressed(Press.Mouse(100, 100));
        _harness.Session.PointerReleased(Press.Mouse(100, 100));

        Assert.Empty(_harness.Session.Board.Objects);
    }

    [Fact]
    public void The_4_pixel_limit_is_measured_on_screen_so_a_small_shape_drawn_zoomed_in_is_kept()
    {
        _harness.Session.Viewport.Show(new BoardView(0, 0, 4f));

        var shape = Drag((100, 100), (100, 108));

        Assert.Equal(new ShapeCorners(25, 25, 25, 27), shape.Corners);
    }

    [Fact]
    public void The_4_pixel_limit_is_measured_on_screen_so_a_large_shape_drawn_zoomed_out_can_be_dropped()
    {
        _harness.Session.Viewport.Show(new BoardView(0, 0, 0.25f));

        DragWithoutChecking((100, 100), (103, 100));

        Assert.Empty(_harness.Session.Board.Objects);
    }

    [Theory]
    [InlineData(ShapeKind.Rectangle, 160f, 130f, 160f, 160f)]
    [InlineData(ShapeKind.Ellipse, 130f, 160f, 160f, 160f)]
    [InlineData(ShapeKind.Triangle, 40f, 130f, 40f, 160f)]
    [InlineData(ShapeKind.Diamond, 130f, 20f, 180f, 20f)]
    public void Shift_makes_the_shape_square_on_its_longer_side_towards_the_pointer(ShapeKind kind, float toX, float toY, float endX, float endY)
    {
        _harness.Session.PanelCommands.SetShapeKind(kind);

        var shape = Drag((100, 100), (toX, toY), Modifiers.Shift);

        Assert.Equal(new ShapeCorners(100, 100, endX, endY), shape.Corners);
    }

    [Theory]
    [InlineData(ShapeKind.Line)]
    [InlineData(ShapeKind.Arrow)]
    public void Shift_turns_a_line_to_the_nearest_15_degree_step_keeping_its_length(ShapeKind kind)
    {
        _harness.Session.PanelCommands.SetShapeKind(kind);

        var shape = Drag((100, 100), (160, 180), Modifiers.Shift);

        Assert.Equal((100f, 100f), (shape.X1, shape.Y1));
        Assert.Equal(150f, shape.X2, 0.001f);
        Assert.Equal(186.6025f, shape.Y2, 0.001f);
    }

    [Fact]
    public void Shift_keeps_a_nearly_flat_line_flat()
    {
        _harness.Session.PanelCommands.SetShapeKind(ShapeKind.Line);

        var shape = Drag((100, 100), (180, 106), Modifiers.Shift);

        Assert.Equal(180.2247f, shape.X2, 0.001f);
        Assert.Equal(100f, shape.Y2, 0.001f);
    }

    [Fact]
    public void The_preview_follows_the_pointer_with_the_Shift_constraint_and_is_not_on_the_board()
    {
        _harness.Session.PointerPressed(Press.Mouse(100, 100));
        _harness.Session.PointerMoved(Press.Mouse(160, 130) with { Modifiers = Modifiers.Shift });

        var preview = Assert.IsAssignableFrom<SpanObject>(_harness.Session.LiveObject);
        Assert.Equal(new ShapeCorners(100, 100, 160, 160), preview.Corners);
        Assert.Empty(_harness.Session.Board.Objects);

        _harness.Session.PointerMoved(Press.Mouse(160, 130));

        Assert.Equal(new ShapeCorners(100, 100, 160, 130), Assert.IsAssignableFrom<SpanObject>(_harness.Session.LiveObject).Corners);
    }

    [Fact]
    public void The_preview_goes_away_on_release()
    {
        Drag((100, 100), (160, 130));

        Assert.Null(_harness.Session.LiveObject);
    }

    [Fact]
    public void With_snap_on_both_ends_go_to_the_nearest_grid_point()
    {
        _harness.Session.ToggleSnap();

        var shape = Drag((55, 70), (130, 135));

        Assert.Equal(new ShapeCorners(40, 80, 120, 120), shape.Corners);
    }

    [Fact]
    public void With_snap_on_the_preview_is_snapped_too()
    {
        _harness.Session.ToggleSnap();

        _harness.Session.PointerPressed(Press.Mouse(55, 70));
        _harness.Session.PointerMoved(Press.Mouse(130, 135));

        Assert.Equal(new ShapeCorners(40, 80, 120, 120), Assert.IsAssignableFrom<SpanObject>(_harness.Session.LiveObject).Corners);
    }

    [Fact]
    public void Snap_works_on_board_positions_so_the_grid_follows_the_pan_and_zoom()
    {
        _harness.Session.Viewport.Show(new BoardView(10, 20, 2f));
        _harness.Session.ToggleSnap();

        var shape = Drag((100, 100), (300, 250));

        Assert.Equal(new ShapeCorners(40, 40, 160, 120), shape.Corners);
    }

    [Fact]
    public void A_shape_snapped_to_a_single_grid_point_is_dropped()
    {
        _harness.Session.ToggleSnap();

        DragWithoutChecking((35, 35), (50, 50));

        Assert.Empty(_harness.Session.Board.Objects);
    }

    [Fact]
    public void Shift_squares_the_snapped_end_not_the_pointer()
    {
        _harness.Session.ToggleSnap();

        var shape = Drag((0, 0), (-15, 25), Modifiers.Shift);

        Assert.Equal(new ShapeCorners(0, 0, 40, 40), shape.Corners);
    }

    [Fact]
    public void Shift_turns_the_snapped_end_of_a_line_so_its_end_may_leave_the_grid()
    {
        _harness.Session.PanelCommands.SetShapeKind(ShapeKind.Line);
        _harness.Session.ToggleSnap();

        var shape = Drag((0, 0), (130, 50), Modifiers.Shift);

        Assert.Equal((0f, 0f), (shape.X1, shape.Y1));
        Assert.Equal(122.1810f, shape.X2, 0.001f);
        Assert.Equal(32.7385f, shape.Y2, 0.001f);
    }

    [Fact]
    public void The_Shape_tool_shows_the_drawing_cursor() => Assert.Equal(CursorKind.Cross, _harness.Session.Cursor);

    [Fact]
    public void A_cancelled_drag_adds_nothing_and_drops_the_preview()
    {
        _harness.Session.PointerPressed(Press.Mouse(100, 100));
        _harness.Session.PointerMoved(Press.Mouse(160, 130));

        _harness.Session.PointerCanceled(Press.Mouse(160, 130));

        Assert.Empty(_harness.Session.Board.Objects);
        Assert.Null(_harness.Session.LiveObject);
    }

    private SpanObject Drag((float X, float Y) from, (float X, float Y) to, Modifiers modifiers = Modifiers.None)
    {
        DragWithoutChecking(from, to, modifiers);
        return Assert.IsAssignableFrom<SpanObject>(Assert.Single(_harness.Session.Board.Objects));
    }

    private void DragWithoutChecking((float X, float Y) from, (float X, float Y) to, Modifiers modifiers = Modifiers.None)
    {
        _harness.Session.PointerPressed(Press.Mouse(from.X, from.Y));
        _harness.Session.PointerMoved(Press.Mouse(to.X, to.Y) with { Modifiers = modifiers });
        _harness.Session.PointerReleased(Press.Mouse(to.X, to.Y) with { Modifiers = modifiers });
    }
}
