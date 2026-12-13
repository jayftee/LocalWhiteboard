using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Transform;

namespace LocalWhiteboard.Domain.Tests.Transform;

/// <summary>Which boxes are the ends of a distribution, and the order the others are placed in, ties included.</summary>
public sealed class DistributionTests
{
    [Fact]
    public void Of_two_reaching_equally_far_left_the_backmost_is_the_first_end() =>
        Assert.Equal([0f, 30f, 100f], Lefts(Box(0, 10), Box(0, 50), Box(100, 10)));

    [Fact]
    public void Of_two_reaching_equally_far_right_the_frontmost_is_the_last_end() =>
        Assert.Equal([0f, 30f, 90f], Lefts(Box(0, 10), Box(60, 40), Box(90, 10)));

    [Fact]
    public void Those_between_keep_the_order_of_their_middles_and_a_tie_puts_the_backmost_first() =>
        Assert.Equal([0f, 30f, 70f, 100f], Lefts(Box(0, 10), Box(40, 20), Box(45, 10), Box(100, 10)));

    [Fact]
    public void Fewer_than_three_boxes_cannot_be_distributed() =>
        Assert.Throws<ArgumentException>(() => Distribution.ShiftsFor([Box(0, 10), Box(20, 10)], DistributeDirection.Horizontal));

    [Fact]
    public void A_direction_that_is_neither_is_refused() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Distribution.ShiftsFor([Box(0, 10), Box(20, 10), Box(40, 10)], (DistributeDirection)2));

    private static Bounds Box(float left, float width) => new(left, 0, width, 10);

    private static IEnumerable<float> Lefts(params Bounds[] boxes) =>
        boxes.Zip(Distribution.ShiftsFor(boxes, DistributeDirection.Horizontal), (box, shift) => box.X + shift.X);
}
