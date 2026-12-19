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

    [Fact]
    public void An_upright_shape_has_no_outline_and_a_rotated_one_has_four_corners()
    {
        Assert.Null(Shape(ShapeKind.Rectangle).Outline);
        Assert.Equal(4, Shape(ShapeKind.Rectangle, angle: QuarterRotation).Outline!.Count);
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
