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

/// <summary>
/// Resizing by the eight handles with the Select tool: one object along its own sides, a group by its shared box. The numbers
/// are the ones in the comments of the UI driver Run-Handles.ps1.
/// </summary>
public sealed class ResizeTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public ResizeTests() => _harness.Session.SetTool(SelectTool.Instance);

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void Each_of_the_eight_handles_moves_exactly_its_own_edge_and_keeps_the_grab_offset_of_the_line_width()
    {
        Put(Rectangle());
        _harness.Click(200, 150);

        _harness.Drag((302, 150), (362, 150));
        Assert.Equal((100f, 100f, 360f, 200f), Corners());
        _harness.Drag((98, 150), (58, 150));
        Assert.Equal((60f, 100f, 360f, 200f), Corners());
        _harness.Drag((210, 202), (210, 252));
        Assert.Equal((60f, 100f, 360f, 250f), Corners());
        _harness.Drag((210, 98), (210, 68));
        Assert.Equal((60f, 70f, 360f, 250f), Corners());
        _harness.Drag((58, 68), (78, 78));
        Assert.Equal((80f, 80f, 360f, 250f), Corners());
        _harness.Drag((362, 252), (402, 282));
        Assert.Equal((80f, 80f, 400f, 280f), Corners());
    }

    [Fact]
    public void The_top_handle_of_a_rectangle_rotated_90_degrees_stretches_it_along_its_own_height()
    {
        var upright = Rectangle();
        Put(upright.Rotated(upright.Middle, MathF.PI / 2));
        _harness.Click(200, 150);

        _harness.Drag((252, 150), (282, 150));

        var resized = Single();
        Near.Equal(200f, resized.Frame.Width);
        Near.Equal(130f, resized.Frame.Height);
        Near.Point((215f, 150f), resized.Middle);
        Near.Equal(MathF.PI / 2, resized.Angle);
    }

    [Fact]
    public void A_groups_side_handle_stretches_every_object_along_one_axis_only()
    {
        Put(Rectangle(), Ellipse());
        _harness.Click(200, 150);
        _harness.Click(525, 140, Modifiers.Shift);

        _harness.Drag((602, 150), (652, 150));

        var shapes = _harness.Session.Board.Objects.Cast<ShapeObject>().ToArray();
        const float Stretch = 554f / 504f;
        Near.Equal(98f + (2f * Stretch), shapes[0].X1);
        Near.Equal(98f + (202f * Stretch), shapes[0].X2);
        Near.Equal(98f + (352f * Stretch), shapes[1].X1);
        Near.Equal(98f + (502f * Stretch), shapes[1].X2);
        Assert.Equal((100f, 200f), (shapes[0].Y1, shapes[0].Y2));
        Assert.Equal((100f, 180f), (shapes[1].Y1, shapes[1].Y2));
    }

    [Fact]
    public void A_shapes_corner_is_free_and_Shift_keeps_its_proportions()
    {
        Put(Boxes.Filled(100, 100, 100, 50));
        _harness.Click(150, 125);

        _harness.Drag((200, 150), (300, 160));
        Assert.Equal(new Bounds(100, 100, 200, 60), Single().Frame);

        _harness.Drag((300, 160), (400, 180), Modifiers.Shift);
        Assert.Equal(new Bounds(100, 100, 300, 90), Single().Frame);
    }

    [Fact]
    public void A_pictures_corner_keeps_its_proportions_and_Shift_frees_it()
    {
        Put(Specimens.Make("picture"));
        _harness.Click(60, 50);

        _harness.Drag((110, 80), (170, 100));
        Near.Box(new Bounds(10, 20, 160, 96), Single().Frame);

        _harness.Drag((170, 116), (170, 100), Modifiers.Shift);
        Near.Box(new Bounds(10, 20, 160, 80), Single().Frame);
    }

    [Fact]
    public void A_group_with_a_picture_keeps_its_proportions_on_a_corner()
    {
        Put(Specimens.Make("picture"), Boxes.Filled(200, 20, 100, 60));
        _harness.Click(60, 50);
        _harness.Click(250, 50, Modifiers.Shift);

        _harness.Drag((300, 80), (590, 80));

        Near.Box(new Bounds(10, 20, 200, 120), _harness.Session.Board.Objects[0].Frame);
    }

    [Fact]
    public void With_snap_on_the_dragged_handle_goes_to_the_grid()
    {
        Put(Boxes.Filled(100, 100, 100, 50));
        _harness.Session.ToggleSnap();
        _harness.Click(150, 125);

        _harness.Drag((200, 125), (227, 125));

        Assert.Equal(new Bounds(100, 100, 140, 50), Single().Frame);
    }

    [Fact]
    public void With_snap_on_a_groups_dragged_handle_goes_to_the_grid()
    {
        Put(Boxes.Filled(100, 100, 50, 50), Boxes.Filled(150, 100, 50, 50));
        _harness.Session.ToggleSnap();
        _harness.Click(125, 125);
        _harness.Click(175, 125, Modifiers.Shift);

        _harness.Drag((200, 125), (295, 125));

        Assert.Equal(280f, _harness.Session.Board.Objects[1].Frame.Right);
    }

    [Fact]
    public void With_snap_on_a_rotated_object_is_not_snapped()
    {
        var upright = Boxes.Filled(100, 100, 100, 50);
        Put(upright.Rotated(upright.Middle, MathF.PI / 2));
        _harness.Session.ToggleSnap();
        _harness.Click(150, 125);

        _harness.Drag((175, 125), (202, 125));

        Near.Equal(77f, Single().Frame.Height);
    }

    [Fact]
    public void The_resize_stops_where_the_drawn_bounds_would_cross_the_workspace_edge()
    {
        Put(new ShapeObject(ShapeKind.Rectangle, new ShapeCorners(49_800, 0, 49_900, 50), new ShapeAppearance(TestColors.Red, 10f, Fill: true)));
        _harness.Session.Viewport.Show(new BoardView(-49_500, 300, 1f));
        _harness.Click(350, 325);

        _harness.Session.PointerPressed(Press.Mouse(395, 325));
        _harness.Session.PointerMoved(Press.Mouse(480, 325));
        _harness.Session.PointerMoved(Press.Mouse(550, 325));
        _harness.Session.PointerReleased(Press.Mouse(550, 325));

        Assert.Equal(new Bounds(49_800, 0, 185, 50), Single().Frame);
    }

    [Fact]
    public void A_resize_is_shown_while_dragging_and_committed_as_one_undo_step_on_release()
    {
        var box = Put(Boxes.Filled(100, 100, 100, 50));
        _harness.Click(150, 125);

        _harness.Session.PointerPressed(Press.Mouse(200, 125));
        _harness.Session.PointerMoved(Press.Mouse(220, 125));
        _harness.Session.PointerMoved(Press.Mouse(250, 125));

        Assert.Equal(new Bounds(100, 100, 150, 50), Assert.Single(_harness.Session.ShownObjects).Frame);
        Assert.Equal([box], _harness.Session.Board.Objects);

        _harness.Session.PointerReleased(Press.Mouse(250, 125));

        Assert.Equal(new Bounds(100, 100, 150, 50), Single().Frame);
        Assert.Equal(box.Id, Single().Id);
        _harness.Session.Board.Undo();
        Assert.Equal([box], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void A_cancelled_resize_leaves_the_board_as_it_was()
    {
        var box = Put(Boxes.Filled(100, 100, 100, 50));
        _harness.Click(150, 125);

        _harness.Session.PointerPressed(Press.Mouse(200, 125));
        _harness.Session.PointerMoved(Press.Mouse(250, 125));
        _harness.Session.PointerCanceled(Press.Mouse(250, 125));

        Assert.Equal([box], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void A_handle_is_pressed_even_where_the_press_would_also_hit_another_object()
    {
        Put(Boxes.Filled(100, 100, 100, 50), Boxes.Filled(195, 100, 100, 50));
        _harness.Click(150, 125);

        _harness.Drag((200, 125), (210, 125), Modifiers.Shift);

        Assert.Equal(new Bounds(100, 100, 110, 50), _harness.Session.Board.Objects[0].Frame);
        Assert.Equal([_harness.Session.Board.Objects[0].Id], _harness.Session.Selection);
    }

    [Fact]
    public void While_resizing_the_cursor_is_the_dragged_handles_even_after_the_pointer_wanders_off_it()
    {
        Put(Boxes.Filled(100, 100, 100, 50));
        _harness.Click(150, 125);

        _harness.Session.PointerPressed(Press.Mouse(200, 125));
        _harness.Session.PointerMoved(Press.Mouse(220, 125));
        Assert.Equal(CursorKind.ResizeWestEast, _harness.Session.Cursor);

        _harness.Session.PointerMoved(Press.Mouse(220, 185));
        Assert.Equal(CursorKind.ResizeWestEast, _harness.Session.Cursor);
    }

    private static ShapeObject Rectangle() =>
        new(ShapeKind.Rectangle, new ShapeCorners(100, 100, 300, 200), new ShapeAppearance(TestColors.Red, 4f, Fill: true));

    private static ShapeObject Ellipse() =>
        new(ShapeKind.Ellipse, new ShapeCorners(450, 100, 600, 180), new ShapeAppearance(TestColors.Red, 4f, Fill: true));

    private BoardObject Single() => Assert.Single(_harness.Session.Board.Objects);

    private (float X1, float Y1, float X2, float Y2) Corners()
    {
        var shape = Assert.IsType<ShapeObject>(Single());
        return (shape.X1, shape.Y1, shape.X2, shape.Y2);
    }

    private BoardObject Put(params BoardObject[] objects)
    {
        _harness.Session.Board.Reset(objects, TestBoards.NoAssets);
        return objects[0];
    }
}
