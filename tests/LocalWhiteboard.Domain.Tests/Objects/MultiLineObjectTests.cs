using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Domain.Transform;

namespace LocalWhiteboard.Domain.Tests.Objects;

public sealed class MultiLineObjectTests
{
    private const float QuarterRotation = MathF.PI / 2;

    private static readonly ShapeCorners _ends = new(0, 0, 220, 140);
    private static readonly (float X, float Y)[] _cornerNodes = [(100, 0), (100, 80)];
    private static readonly (float X, float Y)[] _stairNodes = [(0, 0), (100, 0), (100, 80), (220, 140)];

    [Fact]
    public void Its_nodes_run_from_the_first_end_through_those_between_to_the_second()
    {
        var multiLine = Staircase(ShapeKind.MultiLine);

        Assert.Equal(_stairNodes, multiLine.Nodes);
        Assert.Equal(_ends, multiLine.Corners);
        Assert.Equal(0f, multiLine.Angle);
    }

    [Theory]
    [InlineData(50, 0)]
    [InlineData(101, 40)]
    [InlineData(160, 110)]
    [InlineData(221, 140)]
    public void It_is_hit_on_every_segment(float pointX, float pointY)
    {
        Assert.True(Staircase(ShapeKind.MultiLine).HitTest((pointX, pointY), 0));
    }

    [Theory]
    [InlineData(50, 40)]
    [InlineData(110, 70)]
    [InlineData(160, 30)]
    public void It_is_missed_inside_its_frame_but_off_the_path(float pointX, float pointY)
    {
        Assert.False(Staircase(ShapeKind.MultiLine).HitTest((pointX, pointY), 0));
    }

    [Fact]
    public void Its_frame_and_bounds_take_in_a_node_that_lies_outside_the_two_ends()
    {
        var bent = new MultiLineObject(ShapeKind.MultiLine, new ShapeCorners(0, 0, 100, 0), [(50, -60)], Appearance());

        Near.Box(new Bounds(0, -60, 100, 60), bent.Frame);
        Near.Box(new Bounds(-2, -62, 104, 64), bent.Bounds);
    }

    [Fact]
    public void A_multi_arrows_bounds_also_leave_room_for_its_head()
    {
        Near.Box(new Bounds(-18, -18, 256, 176), Staircase(ShapeKind.MultiArrow).Bounds);
    }

    [Fact]
    public void A_multi_arrows_head_points_along_the_last_segment_that_has_a_length()
    {
        var arrow = new MultiLineObject(ShapeKind.MultiArrow, new ShapeCorners(0, 0, 100, 80), [(100, 0), (100, 80)], Appearance());

        Near.Equal(QuarterRotation, arrow.HeadDirection!.Value);
        Assert.Equal(16f, arrow.ArrowHeadLength);
    }

    [Fact]
    public void A_multi_line_has_no_head_and_neither_has_a_multi_arrow_of_no_length()
    {
        Assert.Null(Staircase(ShapeKind.MultiLine).HeadDirection);
        Assert.Null(new MultiLineObject(ShapeKind.MultiArrow, new ShapeCorners(5, 5, 5, 5), [(5, 5)], Appearance()).HeadDirection);
    }

    [Fact]
    public void Moving_and_scaling_it_carries_every_node_and_keeps_its_id()
    {
        var original = Staircase(ShapeKind.MultiLine);

        var moved = Assert.IsType<MultiLineObject>(original.Transformed(Affine.Scale(0, 0, 2, 3)));

        Assert.Equal([(0f, 0f), (200f, 0f), (200f, 240f), (440f, 420f)], moved.Nodes);
        Assert.Equal(original.Id, moved.Id);
    }

    [Fact]
    public void Rotating_it_swings_every_node_about_the_pivot_and_gives_it_no_angle()
    {
        var rotated = Assert.IsType<MultiLineObject>(Staircase(ShapeKind.MultiLine).Rotated((0, 0), QuarterRotation));

        Assert.Equal(0f, rotated.Angle);
        Near.Point((0, 100), rotated.Nodes[1]);
        Near.Point((-80, 100), rotated.Nodes[2]);
        Near.Point((-140, 220), rotated.Nodes[3]);
    }

    [Fact]
    public void Standing_it_upright_leaves_it_as_it_is()
    {
        var multiLine = Staircase(ShapeKind.MultiArrow);

        Assert.Same(multiLine, multiLine.Upright());
    }

    [Fact]
    public void Resizing_its_frame_scales_the_nodes_with_it()
    {
        var resized = Assert.IsType<MultiLineObject>(Staircase(ShapeKind.MultiLine).Resized((0, 0), (440, 280)));

        Assert.Equal([(0f, 0f), (200f, 0f), (200f, 160f), (440f, 280f)], resized.Nodes);
    }

    [Fact]
    public void Another_colour_or_width_keeps_the_path()
    {
        var changed = Assert.IsType<MultiLineObject>(Staircase(ShapeKind.MultiLine).WithColor(TestColors.Yellow).WithStrokeWidth(9));

        Assert.Equal((TestColors.Yellow, 9f), (changed.Color, changed.Width));
        Assert.Equal(_stairNodes, changed.Nodes);
    }

    [Fact]
    public void It_is_never_filled()
    {
        var made = new MultiLineObject(ShapeKind.MultiLine, _ends, _cornerNodes, Appearance() with { Fill = true });

        Assert.False(made.Fill);
        Assert.Same(made, made.WithFill());
        Assert.Same(made, made.WithoutFill());
    }

    [Fact]
    public void Selected_alone_it_has_a_handle_on_each_node_and_no_resize_handles()
    {
        var box = SelectionBox.Of([Staircase(ShapeKind.MultiLine)])!.Value;

        Assert.Equal(_stairNodes, box.HandlePlaces(1f));
        Assert.Empty(box.VisibleHandles(1f));
        Assert.Null(box.HandleAt((222, 142), 1f, 11f));
        Assert.Null(box.LineEndAt((0, 0), 1f, 11f));
        Assert.False(box.CanRotate);
        Assert.False(box.HitRotateHandle((110, -30), 1f, 11f));
    }

    [Fact]
    public void Each_sort_of_shape_refuses_the_kinds_of_the_others()
    {
        Assert.Throws<ArgumentException>(() => new MultiLineObject(ShapeKind.Line, _ends, [], Appearance()));
        Assert.Throws<ArgumentException>(() => new LineObject(ShapeKind.MultiLine, _ends, Appearance()));
        Assert.Throws<ArgumentException>(() => new ShapeObject(ShapeKind.MultiArrow, _ends, Appearance()));
    }

    private static ShapeAppearance Appearance() => new(TestColors.Red, 4f, Fill: false);

    private static MultiLineObject Staircase(ShapeKind kind) => new(kind, _ends, _cornerNodes, Appearance());
}
