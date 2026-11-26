using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;

namespace LocalWhiteboard.Domain.Tests.Objects;

public sealed class ShapeObjectTests
{
    private const float QuarterRotation = MathF.PI / 2;

    [Fact]
    public void The_frame_is_the_same_whichever_corner_was_dragged_first()
    {
        var forwards = Shape(ShapeKind.Rectangle, new ShapeCorners(10, 20, 110, 70));
        var backwards = Shape(ShapeKind.Rectangle, new ShapeCorners(110, 70, 10, 20));

        Near.Box(new Bounds(10, 20, 100, 50), forwards.Frame);
        Near.Box(forwards.Frame, backwards.Frame);
    }

    [Fact]
    public void The_bounds_add_half_the_line_width_around_the_frame()
    {
        Near.Box(new Bounds(-2, -2, 104, 54), Shape(ShapeKind.Rectangle).Bounds);
    }

    [Theory]
    [InlineData(2f, 14f)]
    [InlineData(5f, 20f)]
    public void An_arrow_head_is_four_line_widths_long_but_at_least_14(float width, float expected)
    {
        Assert.Equal(expected, Shape(ShapeKind.Arrow, width: width).ArrowHeadLength);
    }

    [Fact]
    public void An_arrows_bounds_also_leave_room_for_its_head()
    {
        var arrow = Shape(ShapeKind.Arrow, new ShapeCorners(0, 0, 100, 0), width: 4);

        Near.Box(new Bounds(-18, -18, 136, 36), arrow.Bounds);
    }

    [Theory]
    [InlineData(ShapeKind.Line)]
    [InlineData(ShapeKind.Arrow)]
    public void Lines_and_arrows_are_linear(ShapeKind kind)
    {
        Assert.True(Shape(kind).IsLinear);
    }

    [Theory]
    [InlineData(ShapeKind.Rectangle)]
    [InlineData(ShapeKind.Ellipse)]
    [InlineData(ShapeKind.Triangle)]
    [InlineData(ShapeKind.Diamond)]
    public void Closed_shapes_are_not_linear(ShapeKind kind)
    {
        Assert.False(Shape(kind).IsLinear);
    }

    [Fact]
    public void The_corner_points_of_each_polygon_are_where_they_should_be()
    {
        Assert.Equal(new (float, float)[] { (0, 0), (100, 0), (100, 50), (0, 50) }, Shape(ShapeKind.Rectangle).Vertices());
        Assert.Equal(new (float, float)[] { (50, 0), (100, 50), (0, 50) }, Shape(ShapeKind.Triangle).Vertices());
        Assert.Equal(new (float, float)[] { (50, 0), (100, 25), (50, 50), (0, 25) }, Shape(ShapeKind.Diamond).Vertices());
    }

    [Theory]
    [InlineData(0, 25, 0)]
    [InlineData(50, 0, 0)]
    [InlineData(50, 2, 0)]
    [InlineData(50, 3, 1)]
    public void An_outlined_rectangle_is_hit_along_its_edges(float pointX, float pointY, float tolerance)
    {
        Assert.True(Shape(ShapeKind.Rectangle).HitTest((pointX, pointY), tolerance));
    }

    [Theory]
    [InlineData(50, 3, 0)]
    [InlineData(50, 25, 0)]
    [InlineData(150, 25, 0)]
    public void An_outlined_rectangle_is_missed_away_from_its_edges(float pointX, float pointY, float tolerance)
    {
        Assert.False(Shape(ShapeKind.Rectangle).HitTest((pointX, pointY), tolerance));
    }

    [Fact]
    public void A_filled_rectangle_is_hit_inside_as_well()
    {
        Assert.True(Filled(ShapeKind.Rectangle).HitTest((50, 25), 0));
        Assert.False(Filled(ShapeKind.Rectangle).HitTest((150, 25), 0));
    }

    [Fact]
    public void An_ellipse_is_hit_on_its_curve_and_when_filled_inside_it()
    {
        var outlined = Shape(ShapeKind.Ellipse);
        var filled = Filled(ShapeKind.Ellipse);

        Assert.True(outlined.HitTest((0, 25), 0));
        Assert.True(outlined.HitTest((50, 0), 0));
        Assert.False(outlined.HitTest((50, 25), 0));
        Assert.True(filled.HitTest((50, 25), 0));
        Assert.False(filled.HitTest((200, 25), 0));
        Assert.False(outlined.HitTest((2, 2), 0));
    }

    [Fact]
    public void A_triangle_is_hit_on_its_sides_and_when_filled_inside_but_not_in_the_empty_corners()
    {
        Assert.True(Shape(ShapeKind.Triangle).HitTest((50, 50), 0));
        Assert.False(Shape(ShapeKind.Triangle).HitTest((50, 25), 0));
        Assert.True(Filled(ShapeKind.Triangle).HitTest((50, 25), 0));
        Assert.False(Filled(ShapeKind.Triangle).HitTest((5, 5), 0));
    }

    [Fact]
    public void A_diamond_is_hit_on_its_sides_and_when_filled_inside_but_not_in_the_empty_corners()
    {
        Assert.True(Shape(ShapeKind.Diamond).HitTest((0, 25), 0));
        Assert.False(Shape(ShapeKind.Diamond).HitTest((50, 25), 0));
        Assert.True(Filled(ShapeKind.Diamond).HitTest((50, 25), 0));
        Assert.False(Filled(ShapeKind.Diamond).HitTest((5, 5), 0));
    }

    [Theory]
    [InlineData(50, 0)]
    [InlineData(50, 2)]
    [InlineData(101, 0)]
    public void A_line_is_hit_near_the_segment_and_just_past_its_ends(float pointX, float pointY)
    {
        Assert.True(Shape(ShapeKind.Line, new ShapeCorners(0, 0, 100, 0)).HitTest((pointX, pointY), 0));
        Assert.True(Shape(ShapeKind.Arrow, new ShapeCorners(0, 0, 100, 0)).HitTest((pointX, pointY), 0));
    }

    [Theory]
    [InlineData(50, 3)]
    [InlineData(110, 0)]
    public void A_line_is_missed_away_from_the_segment_and_beyond_its_ends(float pointX, float pointY)
    {
        Assert.False(Shape(ShapeKind.Line, new ShapeCorners(0, 0, 100, 0)).HitTest((pointX, pointY), 0));
        Assert.False(Shape(ShapeKind.Arrow, new ShapeCorners(0, 0, 100, 0)).HitTest((pointX, pointY), 0));
    }

    [Fact]
    public void An_upright_shape_has_no_outline_and_a_rotated_one_has_four_corners()
    {
        Assert.Null(Shape(ShapeKind.Rectangle).Outline);
        Assert.Equal(4, Shape(ShapeKind.Rectangle, angle: QuarterRotation).Outline!.Count);
    }

    [Fact]
    public void Lines_and_arrows_keep_an_angle_like_any_other_shape()
    {
        Near.Equal(1f, Shape(ShapeKind.Line, angle: 1f).Angle);
        Near.Equal(1f, Shape(ShapeKind.Arrow, angle: 1f).Angle);
        Assert.NotNull(Shape(ShapeKind.Line, angle: 1f).Outline);
    }

    [Fact]
    public void A_rotated_rectangle_is_hit_where_it_now_is_and_not_where_it_was()
    {
        var rotated = Filled(ShapeKind.Rectangle, new ShapeCorners(0, 0, 100, 20), angle: QuarterRotation);

        Assert.True(rotated.HitTest((50, -30), 0));
        Assert.True(rotated.HitTest((50, 50), 0));
        Assert.False(rotated.HitTest((90, 10), 0));
        Assert.False(rotated.HitTest((70, 10), 0));
    }

    [Fact]
    public void The_bounds_of_a_rotated_shape_are_the_box_around_its_rotated_corners_plus_the_line_width()
    {
        var rotated = Shape(ShapeKind.Rectangle, new ShapeCorners(0, 0, 100, 20), angle: QuarterRotation);

        Near.Box(new Bounds(38, -42, 24, 104), rotated.Bounds);
    }

    [Fact]
    public void A_shape_rotated_about_its_own_middle_keeps_its_place_and_gains_the_angle()
    {
        var shape = Shape(ShapeKind.Rectangle, new ShapeCorners(0, 0, 100, 20));

        var rotated = Assert.IsType<ShapeObject>(shape.Rotated(shape.Middle, QuarterRotation));

        Near.Equal(QuarterRotation, rotated.Angle);
        Near.Box(shape.Frame, rotated.Frame);
        Assert.Equal(shape.Id, rotated.Id);
    }

    [Fact]
    public void A_shape_rotated_about_another_point_moves_its_middle_around_that_point()
    {
        var shape = Shape(ShapeKind.Rectangle, new ShapeCorners(0, 0, 100, 20));

        var rotated = Assert.IsType<ShapeObject>(shape.Rotated((0, 0), QuarterRotation));

        Near.Point((-10, 50), rotated.Middle);
        Near.Box(new Bounds(-60, 40, 100, 20), rotated.Frame);
        Near.Equal(QuarterRotation, rotated.Angle);
    }

    [Fact]
    public void Four_quarter_rotations_bring_a_shape_back_exactly_to_no_angle()
    {
        BoardObject shape = Filled(ShapeKind.Triangle, new ShapeCorners(10, 20, 90, 60));
        for (var step = 0; step < 4; step++)
        {
            shape = shape.Rotated((30, 40), QuarterRotation);
        }

        var back = (ShapeObject)shape;
        Assert.Equal(0f, back.Angle);
        Near.Box(new Bounds(10, 20, 80, 40), back.Frame);
    }

    [Fact]
    public void Rotating_a_line_swings_its_ends_about_the_pivot()
    {
        var rotated = Assert.IsType<ShapeObject>(Shape(ShapeKind.Line, new ShapeCorners(0, 0, 10, 0)).Rotated((0, 0), QuarterRotation));

        var (start, end) = rotated.Ends();
        Near.Point((0, 0), start);
        Near.Point((0, 10), end);
    }

    [Fact]
    public void A_rotated_line_is_stored_straight_so_its_frame_is_as_thin_as_the_line()
    {
        var diagonal = Shape(ShapeKind.Line, new ShapeCorners(0, 0, 30, 40));

        var rotated = Assert.IsType<ShapeObject>(diagonal.Rotated((15, 20), 0.3f));

        Near.Equal(0f, rotated.Frame.Height);
        Near.Equal(50f, rotated.Frame.Width);
        Near.Point((15, 20), rotated.Middle);
        Near.Equal(MathF.Atan2(40, 30) + 0.3f, rotated.Angle);
    }

    [Fact]
    public void A_line_of_no_length_rotated_is_stored_with_no_angle()
    {
        var dot = Shape(ShapeKind.Line, new ShapeCorners(5, 5, 5, 5));

        var rotated = Assert.IsType<ShapeObject>(dot.Rotated((0, 0), QuarterRotation));

        Assert.Equal(0f, rotated.Angle);
        Near.Point((-5, 5), rotated.Middle);
    }

    [Fact]
    public void A_rotated_arrow_keeps_its_direction_so_its_head_stays_at_the_same_end()
    {
        var arrow = Shape(ShapeKind.Arrow, new ShapeCorners(100, 0, 0, 0));

        var (start, end) = ((ShapeObject)arrow.Rotated((50, 0), MathF.PI)).Ends();

        Near.Point((0, 0), start);
        Near.Point((100, 0), end);
    }

    [Fact]
    public void A_line_rotated_through_a_full_circle_comes_back_to_the_same_place()
    {
        BoardObject line = Shape(ShapeKind.Line, new ShapeCorners(10, 20, 70, 100));
        for (var step = 0; step < 8; step++)
        {
            line = line.Rotated((33, -12), QuarterRotation / 2);
        }

        var (start, end) = ((ShapeObject)line).Ends();
        Assert.Equal(10f, start.X, 0.05f);
        Assert.Equal(20f, start.Y, 0.05f);
        Assert.Equal(70f, end.X, 0.05f);
        Assert.Equal(100f, end.Y, 0.05f);
    }

    [Fact]
    public void An_upright_shape_follows_a_move_and_a_resize_exactly()
    {
        var moved = Assert.IsType<ShapeObject>(Shape(ShapeKind.Rectangle, new ShapeCorners(0, 0, 100, 50)).Transformed(Affine.Translate(10, 5)));
        var stretched = Assert.IsType<ShapeObject>(Shape(ShapeKind.Rectangle, new ShapeCorners(0, 0, 100, 50)).Transformed(Affine.Scale(0, 0, 2, 3)));

        Near.Box(new Bounds(10, 5, 100, 50), moved.Frame);
        Near.Box(new Bounds(0, 0, 200, 150), stretched.Frame);
    }

    [Fact]
    public void A_rotated_shape_moves_by_its_middle_and_scales_evenly_so_it_is_never_sheared()
    {
        var rotated = Shape(ShapeKind.Rectangle, new ShapeCorners(0, 0, 100, 20), angle: QuarterRotation);

        var bigger = Assert.IsType<ShapeObject>(rotated.Transformed(Affine.Scale(0, 0, 2, 2)));
        var stretched = Assert.IsType<ShapeObject>(rotated.Transformed(Affine.Scale(0, 0, 2, 4)));

        Near.Box(new Bounds(0, 0, 200, 40), bigger.Frame);
        Near.Equal(QuarterRotation, bigger.Angle);
        Near.Box(new Bounds(-50, 10, 300, 60), stretched.Frame);
    }

    [Fact]
    public void A_rotated_shape_drawn_backwards_keeps_its_corner_order_when_moved()
    {
        var backwards = Shape(ShapeKind.Arrow, new ShapeCorners(100, 20, 0, 0), angle: QuarterRotation);

        var moved = Assert.IsType<ShapeObject>(backwards.Transformed(Affine.Translate(10, 10)));

        Assert.Equal(new ShapeCorners(110, 30, 10, 10), moved.Corners);
    }

    [Fact]
    public void A_duplicate_of_a_shape_gets_a_new_id_and_the_original_keeps_its_own()
    {
        var shape = Shape(ShapeKind.Ellipse);
        var newId = Guid.NewGuid();

        Assert.Equal(newId, shape.Transformed(Affine.Translate(1, 1), newId).Id);
        Assert.Equal(shape.Id, shape.Transformed(Affine.Translate(1, 1)).Id);
    }

    [Fact]
    public void Changing_the_colour_width_or_fill_keeps_the_shape_its_id_and_its_angle()
    {
        var blue = new Rgb(0, 0, 255);
        var shape = Shape(ShapeKind.Rectangle, angle: 0.5f);

        var recoloured = (ShapeObject)shape.WithColor(blue);
        var thicker = (ShapeObject)shape.WithStrokeWidth(9);
        var filled = (ShapeObject)shape.WithFill();
        var outlined = (ShapeObject)filled.WithoutFill();

        Assert.Equal(blue, recoloured.PrimaryColor);
        Assert.Equal(9f, thicker.Width);
        Assert.True(filled.Fill);
        Assert.False(outlined.Fill);
        Assert.All(new[] { recoloured, thicker, filled, outlined }, changed =>
        {
            Assert.Equal(shape.Id, changed.Id);
            Near.Equal(0.5f, changed.Angle);
            Assert.Equal(shape.Corners, changed.Corners);
        });
    }

    [Fact]
    public void A_shape_keeps_the_corners_and_appearance_it_was_made_with()
    {
        var shape = Filled(ShapeKind.Diamond, new ShapeCorners(1, 2, 3, 4), width: 6);

        Assert.Equal((ShapeKind.Diamond, 1f, 2f, 3f, 4f), (shape.Kind, shape.X1, shape.Y1, shape.X2, shape.Y2));
        Assert.Equal(new ShapeAppearance(TestColors.Red, 6, Fill: true), shape.Appearance);
        Assert.Equal(TestColors.Red, shape.Color);
    }

    private static ShapeObject Shape(ShapeKind kind, ShapeCorners? corners = null, float width = 4, float angle = 0) =>
        new(kind, corners ?? new ShapeCorners(0, 0, 100, 50), new ShapeAppearance(TestColors.Red, width, Fill: false), null, angle);

    private static ShapeObject Filled(ShapeKind kind, ShapeCorners? corners = null, float width = 4, float angle = 0) =>
        new(kind, corners ?? new ShapeCorners(0, 0, 100, 50), new ShapeAppearance(TestColors.Red, width, Fill: true), null, angle);
}
