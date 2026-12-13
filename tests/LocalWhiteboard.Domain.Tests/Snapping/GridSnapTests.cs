using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Snapping;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Domain.Transform;

namespace LocalWhiteboard.Domain.Tests.Snapping;

/// <summary>Snap to grid: where things land when it is on.</summary>
public sealed class GridSnapTests
{
    [Fact]
    public void The_grid_is_every_40_units_like_the_background_pattern()
    {
        Assert.Equal(40f, GridSnap.Step);
        Assert.Equal(0f, BoardLimits.WorkspaceExtent % GridSnap.Step);
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(19.99f, 0f)]
    [InlineData(20f, 40f)]
    [InlineData(20.01f, 40f)]
    [InlineData(39f, 40f)]
    [InlineData(40f, 40f)]
    [InlineData(59f, 40f)]
    [InlineData(60f, 80f)]
    [InlineData(-19.99f, 0f)]
    [InlineData(-20f, -40f)]
    [InlineData(-21f, -40f)]
    [InlineData(-60f, -80f)]
    [InlineData(49_999f, 50_000f)]
    [InlineData(-50_000f, -50_000f)]
    [InlineData(123_456f, 123_440f)]
    public void A_value_goes_to_the_nearest_grid_line_and_halfway_rounds_away_from_zero(float value, float expected)
    {
        Assert.Equal(expected, GridSnap.To(value));
    }

    [Fact]
    public void Snapping_never_moves_a_value_more_than_half_a_step_and_always_lands_on_the_grid_and_twice_changes_nothing()
    {
#pragma warning disable CA5394 // Test data only: the numbers need to be repeatable, not secure.
        var random = new Random(3);
        for (var index = 0; index < 20_000; index++)
        {
            var value = (float)((random.NextDouble() * 100_000) - 50_000);
#pragma warning restore CA5394
            var snapped = GridSnap.To(value);

            Assert.True(OnGrid(snapped));
            Assert.InRange(MathF.Abs(snapped - value), 0f, (GridSnap.Step / 2) + 0.01f);
            Assert.Equal(snapped, GridSnap.To(snapped));
            Assert.Equal(-GridSnap.To(value), GridSnap.To(-value));
        }
    }

    [Fact]
    public void A_point_snaps_both_ways()
    {
        Assert.Equal((120f, 40f), GridSnap.To((113f, 27f)));
        Assert.Equal((-40f, -80f), GridSnap.To((-33f, -61f)));
    }

    [Fact]
    public void A_move_is_changed_so_the_corner_ends_on_a_grid_point()
    {
        var (dx, dy) = GridSnap.Move((113, 127), (50, 30));

        Assert.Equal((47f, 33f), (dx, dy));
        Assert.Equal((160f, 160f), (113 + dx, 127 + dy));
    }

    [Fact]
    public void A_corner_already_on_the_grid_does_not_move_for_a_drag_of_less_than_half_a_step()
    {
        Assert.Equal((0f, 0f), GridSnap.Move((120, 200), (19, -19)));
        Assert.Equal((40f, 0f), GridSnap.Move((120, 200), (21, 5)));
    }

    [Fact]
    public void Wherever_the_corner_starts_and_however_far_it_is_dragged_it_ends_on_the_grid()
    {
#pragma warning disable CA5394 // Test data only: the numbers need to be repeatable, not secure.
        var random = new Random(9);
        for (var index = 0; index < 5_000; index++)
        {
            float originX = (float)((random.NextDouble() * 2000) - 1000), originY = (float)((random.NextDouble() * 2000) - 1000);
            float dx = (float)((random.NextDouble() * 600) - 300), dy = (float)((random.NextDouble() * 600) - 300);
#pragma warning restore CA5394

            var (moveX, moveY) = GridSnap.Move((originX, originY), (dx, dy));

            Assert.True(OnGrid(originX + moveX) && OnGrid(originY + moveY), $"({originX}, {originY}) moved by ({dx}, {dy})");
        }
    }

    [Theory]
    [InlineData(Handle.BottomRight, 320f, 240f)]
    [InlineData(Handle.TopLeft, 320f, 240f)]
    [InlineData(Handle.TopRight, 320f, 240f)]
    [InlineData(Handle.BottomLeft, 320f, 240f)]
    [InlineData(Handle.Right, 320f, 227f)]
    [InlineData(Handle.Left, 320f, 227f)]
    [InlineData(Handle.Top, 313f, 240f)]
    [InlineData(Handle.Bottom, 313f, 240f)]
    public void A_handle_snaps_only_along_the_directions_it_controls(Handle handle, float expectedX, float expectedY)
    {
        Assert.Equal((expectedX, expectedY), GridSnap.HandlePoint(handle, (313, 227), (-1000, -1000)));
    }

    [Fact]
    public void A_handle_is_not_snapped_onto_its_opposite_shape_handle_because_that_would_squash_the_object_flat()
    {
        var (x, y) = GridSnap.HandlePoint(Handle.BottomRight, (118, 330), (120, 100));

        Assert.Equal(118f, x);
        Assert.Equal(320f, y);
    }

    [Fact]
    public void A_side_handle_next_to_its_opposite_shape_handle_is_left_alone_but_one_a_grid_step_away_snaps()
    {
        Assert.Equal(118f, GridSnap.HandlePoint(Handle.Right, (118, 0), (120, 0)).X);
        Assert.Equal(160f, GridSnap.HandlePoint(Handle.Right, (158, 0), (120, 0)).X);
    }

    [Fact]
    public void An_opposite_shape_handle_that_is_off_the_grid_does_not_get_in_the_way_unless_the_snap_would_land_on_it()
    {
        Assert.Equal(120f, GridSnap.HandlePoint(Handle.Right, (121, 0), (117, 0)).X);
    }

    [Fact]
    public void With_nothing_selected_there_is_no_box()
    {
        Assert.Equal(default, GridSnap.FrameBounds([]));
    }

    [Fact]
    public void A_shapes_edge_is_the_corner_it_was_drawn_between_not_the_outside_of_its_line()
    {
        var shape = Rectangle(new ShapeCorners(100, 100, 200, 160), 8);

        var frame = GridSnap.FrameBounds([shape]);

        Near.Box(new Bounds(100, 100, 100, 60), frame);
        Assert.True(shape.Bounds.X < frame.X);
    }

    [Fact]
    public void A_pen_strokes_edge_is_its_points_not_its_width()
    {
        var stroke = new StrokeObject(
            new StrokeAppearance(StrokeTool.Pen, TestColors.Red, 10, PressureSensitive: false),
            [new PenPoint(5, 5, .5f), new PenPoint(105, 55, .5f)]);

        Near.Box(new Bounds(5, 5, 100, 50), GridSnap.FrameBounds([stroke]));
    }

    [Fact]
    public void A_rotated_object_uses_the_box_round_its_rotated_frame()
    {
        var rotated = Rectangle(new ShapeCorners(0, 0, 100, 20), 4, MathF.PI / 2);

        Near.Box(new Bounds(40, -40, 20, 100), GridSnap.FrameBounds([rotated]));
    }

    [Fact]
    public void Several_objects_use_the_box_round_all_their_edges()
    {
        var first = Rectangle(new ShapeCorners(100, 100, 200, 160), 4);
        var second = new NoteObject("n", new Bounds(300, 20, 100, 60), new NoteAppearance(TestColors.Yellow));

        Near.Box(new Bounds(100, 20, 300, 140), GridSnap.FrameBounds([first, second]));
    }

    [Fact]
    public void Moving_a_shape_by_its_edge_puts_the_edge_on_the_grid_where_moving_by_its_outline_would_not()
    {
        var shape = Rectangle(new ShapeCorners(100, 100, 200, 160), 8);
        var frame = GridSnap.FrameBounds([shape]);

        var (dx, dy) = GridSnap.Move((frame.X, frame.Y), (53, 41));
        var moved = shape.Transformed(Affine.Translate(dx, dy));

        Near.Equal(160f, moved.Frame.X);
        Near.Equal(160f, moved.Frame.Y);
        Assert.NotEqual(0f, moved.Bounds.X % GridSnap.Step);
    }

    /// <summary>On a grid line, allowing for the last bits of float rounding (39.99998 is on the line at 40).</summary>
    private static bool OnGrid(float value)
    {
        var rest = MathF.Abs(value) % GridSnap.Step;
        return MathF.Min(rest, GridSnap.Step - rest) < 0.01f;
    }

    private static ShapeObject Rectangle(ShapeCorners corners, float width, float angle = 0f) =>
        new(ShapeKind.Rectangle, corners, new ShapeAppearance(TestColors.Red, width, Fill: false), null, angle);
}
