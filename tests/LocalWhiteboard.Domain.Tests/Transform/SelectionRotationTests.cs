using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Domain.Transform;

namespace LocalWhiteboard.Domain.Tests.Transform;

/// <summary>Working out a rotation from the rotation handle, Shift snapping, and rotating a selection.</summary>
public sealed class SelectionRotationTests
{
    private const float QuarterRotation = MathF.PI / 2;

    [Fact]
    public void The_angle_of_a_point_is_its_direction_from_the_pivot_clockwise_on_screen()
    {
        Near.Equal(0f, SelectionRotation.AngleOf((10, 0), (0, 0)));
        Near.Equal(MathF.PI / 2, SelectionRotation.AngleOf((0, 10), (0, 0)));
        Near.Equal(-MathF.PI / 2, SelectionRotation.AngleOf((0, -10), (0, 0)));
    }

    [Theory]
    [InlineData(0.1f, 0.5f, 0.4f)]
    [InlineData(0.5f, 0.1f, -0.4f)]
    [InlineData(3.0f, -3.0f, 0.2831853f)]
    [InlineData(-3.0f, 3.0f, -0.2831853f)]
    [InlineData(1f, 1f, 0f)]
    public void A_rotation_is_the_shortest_way_from_one_direction_to_another_even_across_the_half_rotation(float from, float to, float expected)
    {
        Near.Equal(expected, SelectionRotation.Delta(from, to));
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(0.1f, 0f)]
    [InlineData(0.14f, MathF.PI / 12)]
    [InlineData(-0.14f, -MathF.PI / 12)]
    [InlineData(1.6f, MathF.PI / 2)]
    public void Snapping_rounds_to_the_nearest_15_degrees(float radians, float expected)
    {
        Near.Equal(expected, SelectionRotation.Snapped(radians));
    }

    [Fact]
    public void Several_objects_snap_their_rotation_as_a_whole()
    {
        var group = new BoardObject[] { Rectangle(0.3f), Rectangle(1.0f) };

        Near.Equal(MathF.PI / 12, SelectionRotation.SnappedDelta(group, 0.28f));
    }

    [Fact]
    public void One_object_snaps_to_end_up_facing_a_multiple_of_15_degrees_not_to_rotate_by_one()
    {
        var tenDegrees = 10 * MathF.PI / 180;
        var rotated = Rectangle(tenDegrees);

        var delta = SelectionRotation.SnappedDelta([rotated], 0f);

        Near.Equal(tenDegrees + delta, MathF.PI / 12);
    }

    [Fact]
    public void A_line_that_was_never_rotated_snaps_by_its_direction_not_by_its_angle_of_zero()
    {
        var diagonal = new ShapeObject(ShapeKind.Line, new ShapeCorners(0, 0, 30, 40), new ShapeAppearance(TestColors.Red, 4, Fill: false));

        var delta = SelectionRotation.SnappedDelta([diagonal], 0f);

        Near.Equal(60f * MathF.PI / 180, SelectionRotation.Direction(diagonal) + delta);
    }

    [Fact]
    public void An_arrow_pointing_left_has_a_direction_of_half_a_rotation()
    {
        var arrow = new ShapeObject(ShapeKind.Arrow, new ShapeCorners(100, 0, 0, 0), new ShapeAppearance(TestColors.Red, 4, Fill: false));

        Near.Equal(MathF.PI, MathF.Abs(SelectionRotation.Direction(arrow)));
    }

    [Fact]
    public void A_single_object_rotates_about_its_own_middle()
    {
        var original = Rectangle();

        var rotated = SelectionRotation.Rotate([original], 0.8f).Single();

        Near.Point(original.Middle, rotated.Middle);
        Near.Equal(0.8f, rotated.Angle);
    }

    [Fact]
    public void Several_objects_swing_round_the_middle_of_their_box_and_rotate_by_the_same_angle()
    {
        BoardObject[] originals = [Rectangle(), new ShapeObject(ShapeKind.Ellipse, new ShapeCorners(300, 0, 400, 50), new ShapeAppearance(TestColors.Red, 4, Fill: true))];
        var box = SelectionBox.Of(originals)!.Value;

        var rotated = SelectionRotation.Rotate(originals, QuarterRotation);

        for (var index = 0; index < 2; index++)
        {
            Near.Point(GeometryMath.Rotate(originals[index].Middle, box.Middle, QuarterRotation), rotated[index].Middle);
            Near.Equal(QuarterRotation, rotated[index].Angle);
        }
    }

    [Fact]
    public void Rotating_nothing_selected_gives_nothing()
    {
        Assert.Empty(SelectionRotation.Rotate([], 1f));
    }

    [Fact]
    public void Rotating_does_not_change_the_originals()
    {
        var original = Rectangle();

        SelectionRotation.Rotate([original], 1f);

        Assert.Equal(0f, original.Angle);
    }

    [Fact]
    public void Text_rotates_with_the_others_in_a_group_like_everything_else()
    {
        var text = Text(new TextBlock("abcd", 300, 0));
        var shape = Rectangle();
        var box = SelectionBox.Of([shape, text])!.Value;

        var rotated = SelectionRotation.Rotate([shape, text], QuarterRotation);

        Near.Point(GeometryMath.Rotate(text.Middle, box.Middle, QuarterRotation), rotated[1].Middle);
        Near.Equal(QuarterRotation, rotated[1].Angle);
    }

    [Fact]
    public void Text_alone_rotates_about_its_own_middle()
    {
        var text = Text(new TextBlock("abcd", 300, 40));

        var rotated = SelectionRotation.Rotate([text], 1f).Single();

        Near.Point(text.Middle, rotated.Middle);
        Near.Equal(1f, rotated.Angle);
    }

    [Fact]
    public void The_workspace_check_says_whether_everything_stays_inside()
    {
        var inside = Rectangle();
        var outside = Outlined(new ShapeCorners(49_990, 0, 50_100, 50));

        Assert.True(SelectionRotation.AllInsideWorkspace([inside]));
        Assert.False(SelectionRotation.AllInsideWorkspace([inside, outside]));
    }

    [Fact]
    public void A_square_near_the_edge_rotated_half_way_to_a_diamond_reaches_further_out_and_is_reported()
    {
        var square = Outlined(new ShapeCorners(49_810, 0, 49_990, 180));

        var diamond = SelectionRotation.Rotate([square], MathF.PI / 4);

        Assert.True(SelectionRotation.AllInsideWorkspace([square]));
        Assert.False(SelectionRotation.AllInsideWorkspace(diamond));
    }

    [Fact]
    public void A_long_thin_shape_near_the_edge_stood_on_end_still_fits_when_it_gets_narrower()
    {
        var flat = Outlined(new ShapeCorners(49_800, 0, 49_990, 20));

        var standing = SelectionRotation.Rotate([flat], QuarterRotation);

        Assert.True(SelectionRotation.AllInsideWorkspace(standing));
    }

    private static ShapeObject Rectangle(float angle = 0f) =>
        new(ShapeKind.Rectangle, new ShapeCorners(0, 0, 100, 50), new ShapeAppearance(TestColors.Red, 4, Fill: true), null, angle);

    private static ShapeObject Outlined(ShapeCorners corners) => new(ShapeKind.Rectangle, corners, new ShapeAppearance(TestColors.Red, 4, Fill: false));

    private static TextObject Text(TextBlock block) => new(block, new TextAppearance(TestColors.Red, 20), FakeTextMeasurer.Instance);
}
