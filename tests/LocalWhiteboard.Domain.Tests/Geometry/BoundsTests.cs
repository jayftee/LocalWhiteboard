using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Tests.Support;

namespace LocalWhiteboard.Domain.Tests.Geometry;

public sealed class BoundsTests
{
    [Fact]
    public void A_box_knows_its_far_edges()
    {
        var box = new Bounds(10, 20, 30, 40);

        Assert.Equal((40f, 60f), (box.Right, box.Bottom));
    }

    [Fact]
    public void A_box_knows_its_middle()
    {
        Assert.Equal((25f, 40f), new Bounds(10, 20, 30, 40).Middle);
    }

    [Theory]
    [InlineData(5, 5, 10, 10)]
    [InlineData(2, 2, 3, 3)]
    [InlineData(-5, -5, 20, 20)]
    public void Boxes_that_overlap_contain_or_surround_each_other_intersect(float left, float top, float width, float height)
    {
        var first = new Bounds(0, 0, 10, 10);
        var second = new Bounds(left, top, width, height);

        Assert.True(first.Intersects(second));
        Assert.True(second.Intersects(first));
    }

    [Theory]
    [InlineData(10, 0, 10, 10)]
    [InlineData(11, 0, 10, 10)]
    [InlineData(0, -10, 10, 10)]
    public void Boxes_that_only_share_an_edge_or_are_apart_do_not_intersect(float left, float top, float width, float height)
    {
        var first = new Bounds(0, 0, 10, 10);
        var second = new Bounds(left, top, width, height);

        Assert.False(first.Intersects(second));
        Assert.False(second.Intersects(first));
    }

    [Fact]
    public void The_union_of_two_boxes_is_the_smallest_box_around_both()
    {
        Near.Box(new Bounds(-5, 0, 25, 40), Bounds.Union(new Bounds(0, 0, 10, 10), new Bounds(-5, 30, 25, 10)));
        Near.Box(new Bounds(0, 0, 100, 100), Bounds.Union(new Bounds(0, 0, 100, 100), new Bounds(10, 10, 5, 5)));
    }
}
