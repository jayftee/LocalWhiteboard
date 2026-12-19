using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;

namespace LocalWhiteboard.Domain.Tests.Objects;

public sealed class SideHandleResizeTests
{
    private const float QuarterRotation = MathF.PI / 2;

    [Fact]
    public void A_side_handle_leaves_the_other_dimension_exactly_alone_whatever_the_pointer_does_across_it()
    {
        var rectangle = Rectangle();

        var wider = (ShapeObject)rectangle.Resized((0, 25), (200, 999), KeptDimension.Height);
        var taller = (ShapeObject)rectangle.Resized((50, 0), (999, 120), KeptDimension.Width);

        Near.Box(new Bounds(0, 0, 200, 50), wider.Frame);
        Near.Box(new Bounds(0, 0, 100, 120), taller.Frame);
    }

    [Fact]
    public void Each_side_handle_of_an_upright_rectangle_moves_only_its_own_edge()
    {
        var rectangle = Rectangle();

        Near.Box(new Bounds(0, 0, 100, 120), ((ShapeObject)rectangle.Resized((50, 0), (80, 120), KeptDimension.Width)).Frame);
        Near.Box(new Bounds(0, -30, 100, 80), ((ShapeObject)rectangle.Resized((50, 50), (20, -30), KeptDimension.Width)).Frame);
        Near.Box(new Bounds(0, 0, 200, 50), ((ShapeObject)rectangle.Resized((0, 25), (200, 40), KeptDimension.Height)).Frame);
        Near.Box(new Bounds(-60, 0, 160, 50), ((ShapeObject)rectangle.Resized((100, 25), (-60, 5), KeptDimension.Height)).Frame);
    }

    [Fact]
    public void A_side_handle_on_a_rotated_object_moves_that_side_along_the_objects_own_axis()
    {
        var rotated = Rectangle(QuarterRotation);
        var opposite = Specimens.FrameCorner(rotated, (0.5f, 1f));

        var taller = (ShapeObject)rotated.Resized(opposite, (105, 25), KeptDimension.Width);

        Near.Point((25, 25), opposite);
        Near.Box(new Bounds(15, -15, 100, 80), taller.Frame);
        Near.Equal(QuarterRotation, taller.Angle);
        Near.Point((65, 25), taller.Middle);
    }

    [Fact]
    public void Pulling_a_side_handle_past_the_opposite_side_grows_the_frame_on_the_other_side_and_mirrors_nothing()
    {
        var flipped = (ShapeObject)Rectangle().Resized((0, 25), (-50, 25), KeptDimension.Height);

        Near.Box(new Bounds(-50, 0, 50, 50), flipped.Frame);
        Assert.Equal(0f, flipped.Angle);
    }

    [Fact]
    public void A_side_handle_on_a_flat_line_changes_its_length_but_never_gives_it_thickness()
    {
        var flat = (StrokeObject)Specimens.Make("flat stroke");

        var longer = (StrokeObject)flat.Resized((0, 0), (160, 50), KeptDimension.Height);
        var sameLength = (StrokeObject)flat.Resized((50, 0), (50, 80), KeptDimension.Width);

        Near.Equal(160f, longer.Frame.Width);
        Assert.All(longer.Points, point => Near.Equal(0f, point.Y));
        Near.Equal(100f, sameLength.Frame.Width);
        Assert.All(sameLength.Points, point => Near.Equal(0f, point.Y));
    }

    [Fact]
    public void A_side_handle_stretches_a_stroke_one_way_only()
    {
        var stroke = (StrokeObject)Specimens.Make("stroke");
        var frame = stroke.Frame;
        var opposite = Specimens.FrameCorner(stroke, (0.5f, 1f));

        var taller = (StrokeObject)stroke.Resized(opposite, (999, opposite.Y - (2 * frame.Height)), KeptDimension.Width);

        Near.Equal(frame.Width, taller.Frame.Width);
        Near.Equal(frame.Height * 2, taller.Frame.Height);
        for (var index = 0; index < stroke.Points.Count; index++)
        {
            Near.Equal((stroke.Points[index].X - frame.X) / frame.Width, (taller.Points[index].X - taller.Frame.X) / taller.Frame.Width);
        }
    }

    [Theory]
    [InlineData("stroke")]
    [InlineData("rectangle")]
    [InlineData("line")]
    public void An_object_with_both_dimensions_can_change_either(string kind)
    {
        var specimen = Specimens.Make(kind);

        Assert.Equal((true, true, false, false), (specimen.CanChangeWidth, specimen.CanChangeHeight, specimen.HasNoWidth, specimen.HasNoHeight));
    }

    [Fact]
    public void A_flat_stroke_has_no_height_and_cannot_change_it()
    {
        var flat = Specimens.Make("flat stroke");

        Assert.Equal((true, false, false, true), (flat.CanChangeWidth, flat.CanChangeHeight, flat.HasNoWidth, flat.HasNoHeight));
    }

    [Fact]
    public void A_vertical_line_has_no_width_and_cannot_change_it()
    {
        var line = new LineObject(ShapeKind.Line, new ShapeCorners(50, 0, 50, 300), new ShapeAppearance(TestColors.Red, 4, Fill: false));

        Assert.True(line.HasNoWidth);
        Assert.False(line.CanChangeWidth);
        Assert.True(line.CanChangeHeight);
    }

    [Fact]
    public void A_rectangle_with_no_height_is_not_flat_so_a_resize_gives_it_height()
    {
        var thin = new ShapeObject(ShapeKind.Rectangle, new ShapeCorners(0, 0, 100, 0), new ShapeAppearance(TestColors.Red, 4, Fill: false));

        var resized = (ShapeObject)thin.Resized((0, 0), (100, 40));

        Assert.False(thin.HasNoHeight);
        Near.Box(new Bounds(0, 0, 100, 40), resized.Frame);
    }

    private static ShapeObject Rectangle(float angle = 0f) =>
        new(ShapeKind.Rectangle, new ShapeCorners(0, 0, 100, 50), new ShapeAppearance(TestColors.Red, 4, Fill: false), null, angle);
}
