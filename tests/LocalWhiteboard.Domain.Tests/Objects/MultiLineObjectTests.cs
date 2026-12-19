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

    [Theory]
    [InlineData(50, 1, 1)]
    [InlineData(99, 40, 2)]
    [InlineData(160, 111, 3)]
    public void The_segment_under_a_point_is_numbered_by_the_node_it_ends_at(float pointX, float pointY, int segment)
    {
        Assert.Equal(segment, Staircase(ShapeKind.MultiLine).SegmentAt((pointX, pointY), 2));
    }

    [Fact]
    public void Off_the_path_there_is_no_segment()
    {
        Assert.Null(Staircase(ShapeKind.MultiLine).SegmentAt((50, 40), 6));
    }

    [Fact]
    public void A_node_added_within_a_segment_splits_it_and_keeps_the_rest()
    {
        var multiLine = Staircase(ShapeKind.MultiArrow);

        var added = multiLine.WithNodeAdded(2, (130, 40));

        Assert.Equal([(0f, 0f), (100f, 0f), (130f, 40f), (100f, 80f), (220f, 140f)], added.Nodes);
        Assert.Equal((multiLine.Id, multiLine.Kind, multiLine.Appearance), (added.Id, added.Kind, added.Appearance));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void A_node_cannot_be_added_outside_the_segments(int segment)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Staircase(ShapeKind.MultiLine).WithNodeAdded(segment, (0, 0)));
    }

    [Fact]
    public void A_removed_node_leaves_its_neighbours_joined_by_one_segment()
    {
        var multiLine = Staircase(ShapeKind.MultiArrow);

        var removed = multiLine.WithNodeRemoved(1);

        Assert.Equal([(0f, 0f), (100f, 80f), (220f, 140f)], removed.Nodes);
        Assert.Equal((multiLine.Id, multiLine.Kind, multiLine.Appearance), (removed.Id, removed.Kind, removed.Appearance));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void An_end_cannot_be_removed(int node)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Staircase(ShapeKind.MultiLine).WithNodeRemoved(node));
    }

    [Fact]
    public void A_moved_end_moves_the_corners_with_it_and_no_other_node()
    {
        var moved = Staircase(ShapeKind.MultiLine).WithNodeMoved(3, (300, 200));

        Assert.Equal([(0f, 0f), (100f, 0f), (100f, 80f), (300f, 200f)], moved.Nodes);
        Assert.Equal(new ShapeCorners(0, 0, 300, 200), moved.Corners);
    }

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

    [Theory]
    [InlineData(40, 40, 20, 20)]
    [InlineData(101, 90, 20, 20)]
    public void A_marquee_reaches_it_where_a_segment_is_drawn(float left, float top, float width, float height)
    {
        Assert.True(Diagonal().IsTouchedBy(new Bounds(left, top, width, height)));
    }

    [Theory]
    [InlineData(60, 10, 30, 30)]
    [InlineData(10, 60, 30, 30)]
    [InlineData(103, 90, 20, 20)]
    public void A_marquee_off_the_drawn_segments_does_not_reach_it(float left, float top, float width, float height)
    {
        Assert.False(Diagonal().IsTouchedBy(new Bounds(left, top, width, height)));
    }

    [Fact]
    public void A_lasso_reaches_it_across_a_segment_with_no_node_inside()
    {
        Assert.True(Diagonal().IsCaughtBy([(40, 30), (60, 30), (60, 55), (40, 55)]));
    }

    [Fact]
    public void A_lasso_beside_a_segment_does_not_reach_it()
    {
        Assert.False(Diagonal().IsCaughtBy([(60, 30), (90, 30), (90, 55), (60, 55)]));
    }

    [Fact]
    public void A_lasso_reaches_it_when_the_segment_passes_through_the_loops_corners()
    {
        Assert.True(Diagonal().IsCaughtBy([(40, 40), (60, 40), (60, 60), (40, 60)]));
    }

    [Fact]
    public void A_flat_lasso_with_nothing_inside_does_not_reach_it()
    {
        Assert.False(Diagonal().IsCaughtBy([(20, 50), (60, 50), (80, 50)]));
    }

    private static MultiLineObject Diagonal() => new(ShapeKind.MultiLine, new ShapeCorners(0, 0, 100, 100), [], Appearance());

    private static ShapeAppearance Appearance() => new(TestColors.Red, 4f, Fill: false);

    private static MultiLineObject Staircase(ShapeKind kind) => new(kind, _ends, _cornerNodes, Appearance());
}
