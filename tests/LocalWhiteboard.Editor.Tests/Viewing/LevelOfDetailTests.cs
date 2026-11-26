using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Viewing;

namespace LocalWhiteboard.Editor.Tests.Viewing;

/// <summary>How much detail is drawn: coarser only when the view is crowded, and coarsest while a crowded view moves.</summary>
public sealed class LevelOfDetailTests
{
    [Theory]
    [InlineData(0, 1f)]
    [InlineData(1_500, 1f)]
    [InlineData(1_501, 1f)]
    [InlineData(6_000, 1f)]
    [InlineData(6_001, 6f)]
    [InlineData(50_000, 6f)]
    public void A_still_view_is_drawn_in_full_detail_unless_it_has_over_6000_objects_in_it(int objectsInView, float detail)
    {
        Assert.Equal(detail, LevelOfDetail.WhileStill(objectsInView));
    }

    [Theory]
    [InlineData(0, 1f)]
    [InlineData(1_500, 1f)]
    [InlineData(1_501, 6f)]
    [InlineData(6_000, 6f)]
    [InlineData(6_001, 12f)]
    [InlineData(50_000, 12f)]
    public void A_moving_view_is_drawn_coarse_over_1500_objects_and_coarsest_over_6000(int objectsInView, float detail)
    {
        Assert.Equal(detail, LevelOfDetail.WhileMoving(objectsInView));
    }

    [Fact]
    public void The_crowding_thresholds_are_1500_and_6000_objects_in_view()
    {
        Assert.Equal(1_500, LevelOfDetail.CrowdedFrom);
        Assert.Equal(6_000, LevelOfDetail.VeryCrowdedFrom);
    }

    [Fact]
    public void A_board_of_1500_objects_or_fewer_is_never_counted_because_it_can_never_be_crowded()
    {
        var objects = TestBoards.Dots(1_500);

        Assert.Equal(0, LevelOfDetail.Crowding(objects, new Bounds(-10, -10, 2_000, 2_000)));
    }

    [Fact]
    public void A_bigger_board_counts_the_objects_that_touch_the_visible_area()
    {
        var objects = TestBoards.Dots(1_501);

        Assert.Equal(1_501, LevelOfDetail.Crowding(objects, new Bounds(-10, -10, 2_000, 2_000)));
        Assert.Equal(7, LevelOfDetail.Crowding(objects, new Bounds(-10, -10, 15, 9)));
        Assert.Equal(0, LevelOfDetail.Crowding(objects, new Bounds(5_000, 5_000, 100, 100)));
    }

    [Fact]
    public void Crowding_needs_the_objects()
    {
        Assert.Throws<ArgumentNullException>(() => LevelOfDetail.Crowding(null!, default));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1_500)]
    public void A_board_of_1500_objects_or_fewer_can_never_be_drawn_coarse(int objectCount)
    {
        Assert.False(LevelOfDetail.CanBeCoarse(objectCount));
    }

    [Fact]
    public void A_board_of_more_than_1500_objects_can_be_drawn_coarse()
    {
        Assert.True(LevelOfDetail.CanBeCoarse(1_501));
    }

    [Fact]
    public void The_view_counts_as_moving_for_250_ms_and_is_refined_60_ms_after_that()
    {
        Assert.Equal(TimeSpan.FromMilliseconds(250), LevelOfDetail.MovingFor);
        Assert.Equal(TimeSpan.FromMilliseconds(310), LevelOfDetail.RefineAfter);
    }
}
