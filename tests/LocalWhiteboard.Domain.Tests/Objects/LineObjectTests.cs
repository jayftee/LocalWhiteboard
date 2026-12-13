using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;

namespace LocalWhiteboard.Domain.Tests.Objects;

public sealed class LineObjectTests
{
    private const float QuarterRotation = MathF.PI / 2;

    [Theory]
    [InlineData(2f, 14f)]
    [InlineData(5f, 20f)]
    public void An_arrow_head_is_four_line_widths_long_but_at_least_14(float width, float expected)
    {
        Assert.Equal(expected, Line(ShapeKind.Arrow, width: width).ArrowHeadLength);
    }

    [Fact]
    public void An_arrows_bounds_also_leave_room_for_its_head()
    {
        var arrow = Line(ShapeKind.Arrow, new ShapeCorners(0, 0, 100, 0), width: 4);

        Near.Box(new Bounds(-18, -18, 136, 36), arrow.Bounds);
    }

    [Theory]
    [InlineData(50, 0)]
    [InlineData(50, 2)]
    [InlineData(101, 0)]
    public void A_line_is_hit_near_the_segment_and_just_past_its_ends(float pointX, float pointY)
    {
        Assert.True(Line(ShapeKind.Line, new ShapeCorners(0, 0, 100, 0)).HitTest((pointX, pointY), 0));
        Assert.True(Line(ShapeKind.Arrow, new ShapeCorners(0, 0, 100, 0)).HitTest((pointX, pointY), 0));
    }

    [Theory]
    [InlineData(50, 3)]
    [InlineData(110, 0)]
    public void A_line_is_missed_away_from_the_segment_and_beyond_its_ends(float pointX, float pointY)
    {
        Assert.False(Line(ShapeKind.Line, new ShapeCorners(0, 0, 100, 0)).HitTest((pointX, pointY), 0));
        Assert.False(Line(ShapeKind.Arrow, new ShapeCorners(0, 0, 100, 0)).HitTest((pointX, pointY), 0));
    }

    [Fact]
    public void Lines_and_arrows_keep_an_angle_like_any_other_shape()
    {
        Near.Equal(1f, Line(ShapeKind.Line, angle: 1f).Angle);
        Near.Equal(1f, Line(ShapeKind.Arrow, angle: 1f).Angle);
        Assert.NotNull(Line(ShapeKind.Line, angle: 1f).Outline);
    }

    [Fact]
    public void Rotating_a_line_swings_its_ends_about_the_pivot()
    {
        var rotated = Assert.IsType<LineObject>(Line(ShapeKind.Line, new ShapeCorners(0, 0, 10, 0)).Rotated((0, 0), QuarterRotation));

        var (start, end) = rotated.Ends();
        Near.Point((0, 0), start);
        Near.Point((0, 10), end);
    }

    [Fact]
    public void A_rotated_line_is_stored_straight_so_its_frame_is_as_thin_as_the_line()
    {
        var diagonal = Line(ShapeKind.Line, new ShapeCorners(0, 0, 30, 40));

        var rotated = Assert.IsType<LineObject>(diagonal.Rotated((15, 20), 0.3f));

        Near.Equal(0f, rotated.Frame.Height);
        Near.Equal(50f, rotated.Frame.Width);
        Near.Point((15, 20), rotated.Middle);
        Near.Equal(MathF.Atan2(40, 30) + 0.3f, rotated.Angle);
    }

    [Fact]
    public void A_line_of_no_length_rotated_is_stored_with_no_angle()
    {
        var dot = Line(ShapeKind.Line, new ShapeCorners(5, 5, 5, 5));

        var rotated = Assert.IsType<LineObject>(dot.Rotated((0, 0), QuarterRotation));

        Assert.Equal(0f, rotated.Angle);
        Near.Point((-5, 5), rotated.Middle);
    }

    [Fact]
    public void A_rotated_arrow_keeps_its_direction_so_its_head_stays_at_the_same_end()
    {
        var arrow = Line(ShapeKind.Arrow, new ShapeCorners(100, 0, 0, 0));

        var (start, end) = ((LineObject)arrow.Rotated((50, 0), MathF.PI)).Ends();

        Near.Point((0, 0), start);
        Near.Point((100, 0), end);
    }

    [Fact]
    public void A_line_rotated_through_a_full_circle_comes_back_to_the_same_place()
    {
        BoardObject line = Line(ShapeKind.Line, new ShapeCorners(10, 20, 70, 100));
        for (var step = 0; step < 8; step++)
        {
            line = line.Rotated((33, -12), QuarterRotation / 2);
        }

        var (start, end) = ((LineObject)line).Ends();
        Assert.Equal(10f, start.X, 0.05f);
        Assert.Equal(20f, start.Y, 0.05f);
        Assert.Equal(70f, end.X, 0.05f);
        Assert.Equal(100f, end.Y, 0.05f);
    }

    [Fact]
    public void A_rotated_shape_drawn_backwards_keeps_its_corner_order_when_moved()
    {
        var backwards = Line(ShapeKind.Arrow, new ShapeCorners(100, 20, 0, 0), angle: QuarterRotation);

        var moved = Assert.IsType<LineObject>(backwards.Transformed(Affine.Translate(10, 10)));

        Assert.Equal(new ShapeCorners(110, 30, 10, 10), moved.Corners);
    }

    private static LineObject Line(ShapeKind kind, ShapeCorners? corners = null, float width = 4, float angle = 0) =>
        new(kind, corners ?? new ShapeCorners(0, 0, 100, 50), new ShapeAppearance(TestColors.Red, width, Fill: false), null, angle);
}
