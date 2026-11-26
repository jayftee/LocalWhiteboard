using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Tests.Support;

namespace LocalWhiteboard.Domain.Tests.Geometry;

public sealed class GeometryMathTests
{
    private const float QuarterRotation = MathF.PI / 2;

    private static readonly (float X, float Y)[] _squareCorners = [(0, 0), (10, 0), (10, 10), (0, 10)];
    private static readonly (float X, float Y)[] _lShapeCorners = [(0, 0), (10, 0), (10, 4), (4, 4), (4, 10), (0, 10)];

    [Fact]
    public void A_point_inside_a_square_is_in_it_and_one_outside_is_not()
    {
        Assert.True(GeometryMath.PointInPolygon((5, 5), _squareCorners));
        Assert.False(GeometryMath.PointInPolygon((15, 5), _squareCorners));
        Assert.False(GeometryMath.PointInPolygon((5, -1), _squareCorners));
    }

    [Fact]
    public void The_notch_of_a_concave_polygon_is_outside_it()
    {
        Assert.True(GeometryMath.PointInPolygon((2, 8), _lShapeCorners));
        Assert.True(GeometryMath.PointInPolygon((8, 2), _lShapeCorners));
        Assert.False(GeometryMath.PointInPolygon((8, 8), _lShapeCorners));
    }

    [Fact]
    public void A_quarter_rotation_is_clockwise_as_seen_on_screen_where_y_points_down()
    {
        Near.Point((0, 1), GeometryMath.Rotate((1, 0), (0, 0), QuarterRotation));
        Near.Point((-1, 0), GeometryMath.Rotate((0, 1), (0, 0), QuarterRotation));
    }

    [Fact]
    public void Rotating_by_nothing_returns_the_same_point_exactly()
    {
        Assert.Equal((12.5f, -7.25f), GeometryMath.Rotate((12.5f, -7.25f), (3, 4), 0f));
    }

    [Fact]
    public void Rotating_is_about_the_pivot_not_the_origin()
    {
        Near.Point((10, 11), GeometryMath.Rotate((11, 10), (10, 10), QuarterRotation));
        Near.Point((10, 10), GeometryMath.Rotate((10, 10), (10, 10), 1.234f));
    }

    [Fact]
    public void Four_quarter_rotations_and_a_rotation_followed_by_its_opposite_return_to_the_start()
    {
        (float X, float Y) point = (37.5f, -12f);
        for (var count = 0; count < 4; count++)
        {
            point = GeometryMath.Rotate(point, (5, 6), QuarterRotation);
        }

        Near.Point((37.5f, -12f), point);

        var rotated = GeometryMath.Rotate((37.5f, -12f), (5, 6), 0.7f);
        Near.Point((37.5f, -12f), GeometryMath.Rotate(rotated, (5, 6), -0.7f));
    }

    [Fact]
    public void Rotating_keeps_the_distance_to_the_pivot()
    {
        var (rotatedX, rotatedY) = GeometryMath.Rotate((30, 40), (0, 0), 1.1f);

        Near.Equal(50f, GeometryMath.Hypot(rotatedX, rotatedY));
    }

    [Fact]
    public void Hypot_is_the_length_of_the_diagonal()
    {
        Near.Equal(5f, GeometryMath.Hypot(3, 4));
        Near.Equal(5f, GeometryMath.Hypot(-3, -4));
        Near.Equal(0f, GeometryMath.Hypot(0, 0));
    }

    [Theory]
    [InlineData(50, 7, 7)]
    [InlineData(-3, 4, 5)]
    [InlineData(103, 4, 5)]
    [InlineData(50, 0, 0)]
    public void Distance_to_a_segment_is_to_its_nearest_point(float pointX, float pointY, float expected)
    {
        Near.Equal(expected, GeometryMath.DistanceToSegment((pointX, pointY), (0, 0), (100, 0)));
    }

    [Fact]
    public void Distance_to_a_segment_of_no_length_is_the_distance_to_that_point()
    {
        Near.Equal(5f, GeometryMath.DistanceToSegment((3, 4), (0, 0), (0, 0)));
    }

    [Fact]
    public void Distance_to_a_slanted_segment_is_measured_at_right_angles()
    {
        Near.Equal(10f / MathF.Sqrt(2), GeometryMath.DistanceToSegment((10, 0), (0, 0), (10, 10)));
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(MathF.PI * 2, 0f)]
    [InlineData(-MathF.PI * 2, 0f)]
    [InlineData(MathF.PI, MathF.PI)]
    [InlineData(-MathF.PI, MathF.PI)]
    [InlineData(MathF.PI * 1.5f, -MathF.PI / 2)]
    [InlineData(-MathF.PI * 1.5f, MathF.PI / 2)]
    [InlineData(1e-6f, 0f)]
    [InlineData(0.5f, 0.5f)]
    public void Angles_are_kept_between_minus_pi_and_pi(float angle, float expected)
    {
        Near.Equal(expected, GeometryMath.NormalizeAngle(angle));
    }

    [Theory]
    [InlineData(MathF.PI * 2)]
    [InlineData(-MathF.PI * 2)]
    [InlineData(1e-6f)]
    [InlineData(-1e-6f)]
    public void A_full_rotation_or_one_too_small_to_see_comes_back_to_exactly_no_rotation(float angle)
    {
        Assert.Equal(0f, GeometryMath.NormalizeAngle(angle));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void A_bad_angle_becomes_no_rotation(float angle)
    {
        Assert.Equal(0f, GeometryMath.NormalizeAngle(angle));
    }

    [Fact]
    public void The_corners_of_an_upright_frame_run_clockwise_from_the_top_left()
    {
        var corners = GeometryMath.FrameCorners(new Bounds(0, 0, 4, 2), 0f);

        Assert.Equal(new (float, float)[] { (0, 0), (4, 0), (4, 2), (0, 2) }, corners);
    }

    [Fact]
    public void A_frame_rotated_a_quarter_stands_on_its_end_about_its_middle()
    {
        var corners = GeometryMath.FrameCorners(new Bounds(0, 0, 4, 2), QuarterRotation);

        Near.Point((3, -1), corners[0]);
        Near.Point((3, 3), corners[1]);
        Near.Point((1, 3), corners[2]);
        Near.Point((1, -1), corners[3]);
    }

    [Fact]
    public void The_bounds_of_an_upright_frame_are_the_frame_itself()
    {
        var frame = new Bounds(1, 2, 4, 2);

        Assert.Equal(frame, GeometryMath.RotatedFrameBounds(frame, 0f));
    }

    [Theory]
    [InlineData(QuarterRotation)]
    [InlineData(0.6f)]
    [InlineData(-2.5f)]
    public void The_bounds_of_a_rotated_frame_are_the_box_around_its_rotated_corners(float angle)
    {
        var frame = new Bounds(1, 2, 4, 2);

        Near.Box(GeometryMath.BoundsOfPoints(GeometryMath.FrameCorners(frame, angle)), GeometryMath.RotatedFrameBounds(frame, angle));
    }

    [Fact]
    public void A_frame_rotated_a_quarter_has_upright_bounds_standing_on_its_end_about_its_middle()
    {
        Near.Box(new Bounds(1, -1, 2, 4), GeometryMath.RotatedFrameBounds(new Bounds(0, 0, 4, 2), QuarterRotation));
    }

    [Fact]
    public void The_bounds_of_points_are_the_smallest_box_that_holds_them()
    {
        Near.Box(new Bounds(-3, -2, 8, 7), GeometryMath.BoundsOfPoints([(0, 0), (5, 5), (-3, 1), (2, -2)]));
    }
}
