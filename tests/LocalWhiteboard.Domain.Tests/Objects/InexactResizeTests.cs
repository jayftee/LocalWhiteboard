using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;

namespace LocalWhiteboard.Domain.Tests.Objects;

public sealed class InexactResizeTests
{
    [Fact]
    public void An_object_that_takes_a_different_size_still_keeps_the_opposite_shape_handle_where_it_was()
    {
        var box = new WholeTensBox(new Bounds(0, 0, 100, 50));

        var resized = box.Resized((0, 0), (133, 72));

        Near.Box(new Bounds(0, 0, 140, 80), resized.Frame);
    }

    [Fact]
    public void Dragged_back_past_the_opposite_shape_handle_it_grows_away_from_the_opposite_shape_handle_on_the_other_side()
    {
        var box = new WholeTensBox(new Bounds(0, 0, 100, 50));

        var resized = box.Resized((100, 50), (67, 28));

        Near.Box(new Bounds(60, 20, 40, 30), resized.Frame);
    }

    [Fact]
    public void On_the_dimension_a_side_handle_leaves_alone_the_near_edge_stays()
    {
        var box = new WholeTensBox(new Bounds(0, 0, 95, 50));

        var resized = box.Resized((47.5f, 0), (999, 72), KeptDimension.Width);

        Near.Box(new Bounds(0, 0, 100, 80), resized.Frame);
    }

    [Fact]
    public void A_rotated_object_that_takes_a_different_size_keeps_its_opposite_shape_handle_and_its_angle()
    {
        var box = new WholeTensBox(new Bounds(0, 0, 100, 50), 0.7f);
        var opposite = Specimens.FrameCorner(box, (0, 0));
        var pointer = GeometryMath.Rotate((opposite.X + 133, opposite.Y + 72), opposite, 0.7f);

        var resized = box.Resized(opposite, pointer);

        Near.Point(opposite, Specimens.FrameCorner(resized, (0, 0)));
        Near.Equal(140f, resized.Frame.Width);
        Near.Equal(80f, resized.Frame.Height);
        Near.Equal(0.7f, resized.Angle);
    }

    [Fact]
    public void An_object_with_no_colour_line_or_fill_ignores_those_edits()
    {
        var box = new WholeTensBox(new Bounds(0, 0, 100, 50));

        Assert.Null(box.PrimaryColor);
        Assert.Same(box, box.WithColor(TestColors.Red));
        Assert.Same(box, box.WithStrokeWidth(9));
        Assert.Same(box, box.WithFill());
        Assert.Same(box, box.WithoutFill());
        Assert.Equal(0f, box.Reach);
    }
}
