using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>The lasso: strokes are picked by any point inside the loop, other objects by their middle or a corner.</summary>
public sealed class LassoToolTests : IDisposable
{
    private static readonly (float X, float Y)[] _squareCorners = [(100, 100), (300, 100), (300, 300), (100, 300)];

    private readonly SessionHarness _harness = new();

    public LassoToolTests() => _harness.Session.SetTool(LassoTool.Instance);

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void A_stroke_with_one_point_inside_the_loop_is_picked_and_the_tool_switches_to_Select()
    {
        var stroke = Ink((50, 200), (150, 200), (400, 200));
        Put(stroke);

        DrawLoop(_squareCorners);

        Assert.Equal([stroke.Id], _harness.Session.Selection);
        Assert.Same(SelectTool.Instance, _harness.Session.ActiveTool);
    }

    [Fact]
    public void A_stroke_that_only_crosses_the_loop_between_its_points_is_not_picked()
    {
        Put(Ink((50, 200), (400, 200)));

        DrawLoop(_squareCorners);

        Assert.Empty(_harness.Session.Selection);
    }

    [Theory]
    [InlineData(Modifiers.Shift)]
    [InlineData(Modifiers.Control)]
    public void A_lasso_with_Shift_or_Ctrl_adds_what_it_picks_after_the_selection(Modifiers modifiers)
    {
        var (outside, inside) = SelectOutsideThenChooseLasso();

        DrawLoop(_squareCorners, modifiers);

        Assert.Equal([outside.Id, inside.Id], _harness.Session.Selection);
        Assert.Same(SelectTool.Instance, _harness.Session.ActiveTool);
    }

    [Fact]
    public void A_lasso_with_Ctrl_keeps_the_place_of_what_was_already_selected()
    {
        var back = Boxes.Filled(150, 150, 20, 20);
        var front = Boxes.Filled(200, 200, 20, 20);
        Put(back, front);
        _harness.Session.SetTool(SelectTool.Instance);
        _harness.Click(210, 210);
        _harness.Session.SetTool(LassoTool.Instance);

        DrawLoop(_squareCorners, Modifiers.Control);

        Assert.Equal([front.Id, back.Id], _harness.Session.Selection);
    }

    [Fact]
    public void A_lasso_without_Shift_or_Ctrl_replaces_the_selection()
    {
        var (_, inside) = SelectOutsideThenChooseLasso();

        DrawLoop(_squareCorners);

        Assert.Equal([inside.Id], _harness.Session.Selection);
    }

    [Fact]
    public void A_lasso_with_Ctrl_that_picks_nothing_keeps_the_selection_and_the_tool()
    {
        var (outside, _) = SelectOutsideThenChooseLasso();

        DrawLoop([(700, 100), (800, 100), (800, 200), (700, 200)], Modifiers.Control);

        Assert.Equal([outside.Id], _harness.Session.Selection);
        Assert.Same(LassoTool.Instance, _harness.Session.ActiveTool);
    }

    [Fact]
    public void The_lasso_picks_backmost_first()
    {
        var back = Boxes.Filled(150, 150, 20, 20);
        var front = Boxes.Filled(200, 200, 20, 20);
        Put(back, front);

        DrawLoop(_squareCorners);

        Assert.Equal([back.Id, front.Id], _harness.Session.Selection);
    }

    [Fact]
    public void A_rotated_stroke_is_picked_by_where_its_points_appear()
    {
        var rotated = Ink((350, 200), (450, 200)).Rotated((300, 200), MathF.PI);
        Put(rotated);

        DrawLoop(_squareCorners);

        Assert.Equal([rotated.Id], _harness.Session.Selection);
    }

    [Fact]
    public void Another_object_is_picked_when_its_middle_is_inside_even_with_no_corner_inside()
    {
        var big = Boxes.Filled(50, 50, 300, 300);
        Put(big);

        DrawLoop(_squareCorners);

        Assert.Equal([big.Id], _harness.Session.Selection);
    }

    [Theory]
    [InlineData(250f, 250f)]
    [InlineData(20f, 250f)]
    [InlineData(250f, 20f)]
    [InlineData(20f, 20f)]
    public void Another_object_is_picked_when_one_corner_of_its_bounds_is_inside(float left, float top)
    {
        var box = Boxes.Filled(left, top, 100, 100);
        Put(box);

        DrawLoop(_squareCorners);

        Assert.Equal([box.Id], _harness.Session.Selection);
    }

    [Fact]
    public void Another_object_overlapping_the_loop_with_no_corner_or_middle_inside_is_not_picked()
    {
        Put(Boxes.Filled(50, 260, 300, 100));

        DrawLoop(_squareCorners);

        Assert.Empty(_harness.Session.Selection);
    }

    [Fact]
    public void Corners_are_those_of_the_drawn_bounds_including_the_line_width()
    {
        var outlined = new ShapeObject(
            ShapeKind.Rectangle, new ShapeCorners(305, 305, 400, 400), new ShapeAppearance(TestColors.Red, 20f, Fill: false));
        Put(outlined);

        DrawLoop(_squareCorners);

        Assert.Equal([outlined.Id], _harness.Session.Selection);
    }

    [Fact]
    public void Several_objects_can_be_picked_at_once()
    {
        var stroke = Ink((200, 200), (210, 210));
        var box = Boxes.Filled(150, 150, 20, 20);
        Put(stroke, box, Boxes.Filled(500, 500, 20, 20));

        DrawLoop(_squareCorners);

        Assert.Equal(new HashSet<Guid> { stroke.Id, box.Id }, _harness.Session.Selection.ToHashSet());
    }

    [Fact]
    public void When_nothing_is_picked_the_tool_stays_Lasso_and_nothing_is_selected()
    {
        Put(Boxes.Filled(500, 500, 20, 20));

        DrawLoop(_squareCorners);

        Assert.Empty(_harness.Session.Selection);
        Assert.Same(LassoTool.Instance, _harness.Session.ActiveTool);
    }

    [Fact]
    public void After_the_switch_the_picked_objects_can_be_moved_at_once()
    {
        var box = Boxes.Filled(150, 150, 20, 20);
        Put(box);
        DrawLoop(_squareCorners);

        _harness.Session.PointerPressed(Press.Mouse(160, 160));
        _harness.Session.PointerMoved(Press.Mouse(170, 180));
        _harness.Session.PointerReleased(Press.Mouse(170, 180));

        Assert.Equal(new Bounds(160, 170, 20, 20), Assert.Single(_harness.Session.Board.Objects).Bounds);
    }

    [Fact]
    public void A_loop_of_fewer_than_3_points_picks_nothing()
    {
        Put(Boxes.Filled(150, 150, 20, 20));

        DrawLoop([(100, 100), (300, 300)]);

        Assert.Empty(_harness.Session.Selection);
        Assert.Same(LassoTool.Instance, _harness.Session.ActiveTool);
    }

    [Fact]
    public void Points_no_more_than_2_screen_pixels_from_the_last_are_left_out_of_the_loop()
    {
        _harness.Session.Viewport.Show(new BoardView(0, 0, 2f));
        _harness.Session.PointerPressed(Press.Mouse(100, 100));

        _harness.Session.PointerMoved(Press.Mouse(102, 100));
        _harness.Session.PointerMoved(Press.Mouse(102.1f, 100));

        Assert.Equal([(50f, 50f), (51.05f, 50f)], _harness.Session.LassoLoop);
    }

    [Fact]
    public void The_loop_is_shown_while_drawing_and_goes_away_on_release()
    {
        Assert.Null(_harness.Session.LassoLoop);

        _harness.Session.PointerPressed(Press.Mouse(100, 100));
        _harness.Session.PointerMoved(Press.Mouse(200, 100));

        Assert.Equal([(100f, 100f), (200f, 100f)], _harness.Session.LassoLoop);
        Assert.Equal(CursorKind.Cross, _harness.Session.Cursor);

        _harness.Session.PointerReleased(Press.Mouse(200, 100));

        Assert.Null(_harness.Session.LassoLoop);
    }

    [Fact]
    public void The_lasso_does_not_change_the_board()
    {
        Put(Boxes.Filled(150, 150, 20, 20));

        DrawLoop(_squareCorners);

        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void The_Lasso_tool_shows_the_drawing_cursor() => Assert.Equal(CursorKind.Cross, _harness.Session.Cursor);

    private static StrokeObject Ink(params (float X, float Y)[] points) =>
        new(new StrokeAppearance(StrokeTool.Pen, TestColors.Red, 2f, false), [.. points.Select(point => new PenPoint(point.X, point.Y, 0.5f))]);

    private void Put(params BoardObject[] objects) => _harness.Session.Board.Reset(objects, TestBoards.NoAssets);

    private void DrawLoop((float X, float Y)[] points, Modifiers modifiers = Modifiers.None)
    {
        _harness.Session.PointerPressed(Press.Mouse(points[0].X, points[0].Y) with { Modifiers = modifiers });
        foreach (var point in points.Skip(1))
        {
            _harness.Session.PointerMoved(Press.Mouse(point.X, point.Y) with { Modifiers = modifiers });
        }

        _harness.Session.PointerReleased(Press.Mouse(points[^1].X, points[^1].Y) with { Modifiers = modifiers });
    }

    private (BoardObject Outside, BoardObject Inside) SelectOutsideThenChooseLasso()
    {
        var outside = Boxes.Filled(500, 500, 20, 20);
        var inside = Boxes.Filled(150, 150, 20, 20);
        Put(outside, inside);
        _harness.Session.SetTool(SelectTool.Instance);
        _harness.Click(510, 510);
        _harness.Session.SetTool(LassoTool.Instance);
        return (outside, inside);
    }
}
