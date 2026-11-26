using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Pictures;

namespace LocalWhiteboard.Editor.Tests.Pictures;

/// <summary>
/// How objects fit on a picture of them, and what Copy as picture copies. A picture is the box plus 80 (a 40-unit margin each
/// side), times the scale, so 100 × 50 at twice the size is 360 × 260.
/// </summary>
public sealed class PictureLayoutTests
{
    private const float Side = 8000f;

    [Fact]
    public void A_small_board_is_drawn_at_twice_the_size_with_a_40_unit_margin_on_every_side()
    {
        var layout = PictureLayout.Of(new Bounds(0, 0, 100, 50), Side);

        Assert.Equal(2f, layout.Scale);
        Assert.Equal((360, 260), (layout.Width, layout.Height));
    }

    [Fact]
    public void The_pictures_top_left_is_the_boxs_top_left_less_the_margin_so_the_box_lands_one_margin_in_wherever_it_is_on_the_board()
    {
        var layout = PictureLayout.Of(new Bounds(500, -300, 100, 50), Side);

        Assert.Equal((-460f, 340f), (layout.OffsetX, layout.OffsetY));
        Near.Equal(PictureLayout.Margin * layout.Scale, (500 + layout.OffsetX) * layout.Scale);
        Near.Equal(PictureLayout.Margin * layout.Scale, (-300 + layout.OffsetY) * layout.Scale);
    }

    [Fact]
    public void The_far_corner_of_the_box_lands_one_margin_in_from_the_far_corner_of_the_picture()
    {
        var box = new Bounds(-70, 120, 333, 217);

        var layout = PictureLayout.Of(box, Side);

        var margin = PictureLayout.Margin * layout.Scale;
        Assert.InRange(layout.Width - ((box.Right + layout.OffsetX) * layout.Scale), margin - 1f, margin + 1f);
        Assert.InRange(layout.Height - ((box.Bottom + layout.OffsetY) * layout.Scale), margin - 1f, margin + 1f);
    }

    [Fact]
    public void A_board_too_big_for_the_largest_side_is_drawn_smaller_so_its_wide_side_just_fits_and_it_keeps_its_shape()
    {
        var layout = PictureLayout.Of(new Bounds(0, 0, 20_000, 10_000), Side);

        Assert.True(layout.Scale < 1f);
        Assert.InRange(layout.Width, 7_999, 8_001);
        Assert.True(layout.Height < layout.Width);
        Near.Equal((20_000f + 80) / (10_000f + 80), (float)layout.Width / layout.Height);
    }

    [Fact]
    public void A_tall_board_is_limited_by_its_height()
    {
        var layout = PictureLayout.Of(new Bounds(0, 0, 500, 30_000), Side);

        Assert.InRange(layout.Height, 7_999, 8_001);
        Assert.True(layout.Width < 200);
    }

    [Theory]
    [InlineData(4000f)]
    [InlineData(8000f)]
    [InlineData(500f)]
    public void The_picture_never_passes_the_largest_side_by_more_than_the_pixel_that_rounding_up_can_add(float largest)
    {
        foreach (var (width, height) in new[] { (10f, 10f), (3000f, 700f), (100_000f, 100_000f), (50f, 90_000f) })
        {
            var layout = PictureLayout.Of(new Bounds(0, 0, width, height), largest);

            Assert.True(layout.Width <= largest + 1 && layout.Height <= largest + 1, $"{width} x {height} at {largest}: {layout.Width} x {layout.Height}");
        }
    }

    [Fact]
    public void The_whole_workspace_still_makes_a_picture_that_fits()
    {
        var layout = PictureLayout.Of(new Bounds(-BoardLimits.WorkspaceExtent, -BoardLimits.WorkspaceExtent, 2 * BoardLimits.WorkspaceExtent, 2 * BoardLimits.WorkspaceExtent), 4000f);

        Assert.InRange(layout.Width, 3_999, 4_001);
        Assert.Equal(layout.Width, layout.Height);
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(300f, 0f)]
    [InlineData(0f, 300f)]
    public void A_box_with_no_width_or_no_height_like_a_dot_or_a_straight_line_still_gets_a_picture_with_its_margin(float width, float height)
    {
        var layout = PictureLayout.Of(new Bounds(10, 10, width, height), Side);

        Assert.True(layout.Width >= 160 && layout.Height >= 160);
        Assert.Equal(2f, layout.Scale);
    }

    [Fact]
    public void A_bigger_box_never_gets_a_bigger_scale()
    {
        var previous = float.MaxValue;
        for (var size = 100f; size <= 60_000; size *= 1.5f)
        {
            var scale = PictureLayout.Of(new Bounds(0, 0, size, size), Side).Scale;

            Assert.True(scale <= previous);
            previous = scale;
        }
    }

    [Fact]
    public void The_scale_is_never_more_than_two_however_small_the_board()
    {
        Assert.Equal(PictureLayout.LargestScale, PictureLayout.Of(new Bounds(0, 0, 1, 1), 10_000f).Scale);
    }

    [Fact]
    public void With_a_selection_only_the_selection_is_copied()
    {
        var chosenObjects = new BoardObject[] { TestBoards.Dot(1) };
        var boardObjects = new BoardObject[] { TestBoards.Dot(1), TestBoards.Dot(2), TestBoards.Dot(3) };

        Assert.Same(chosenObjects, PictureLayout.ObjectsToCopy(chosenObjects, boardObjects));
    }

    [Fact]
    public void With_nothing_selected_the_whole_board_is_copied()
    {
        var boardObjects = new BoardObject[] { TestBoards.Dot(1), TestBoards.Dot(2) };

        Assert.Same(boardObjects, PictureLayout.ObjectsToCopy([], boardObjects));
    }

    [Fact]
    public void On_an_empty_board_with_nothing_selected_there_is_nothing_to_copy()
    {
        Assert.Empty(PictureLayout.ObjectsToCopy([], []));
    }

    [Fact]
    public void A_rotated_selection_is_laid_out_by_its_rotated_bounds_so_100_by_20_on_its_side_is_20_by_100()
    {
        var rotated = new ShapeObject(ShapeKind.Rectangle, new ShapeCorners(0, 0, 100, 20), new ShapeAppearance(TestColors.Red, 0, Fill: true), null, MathF.PI / 2);

        var layout = PictureLayout.Of(Board.BoundsOf([rotated])!.Value, Side);

        Assert.Equal((200, 360), (layout.Width, layout.Height));
    }
}
