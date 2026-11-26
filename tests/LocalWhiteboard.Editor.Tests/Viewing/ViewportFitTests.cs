using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Viewing;
using LocalWhiteboard.Persistence;
using Microsoft.Extensions.Time.Testing;

namespace LocalWhiteboard.Editor.Tests.Viewing;

/// <summary>Fit: showing all the content, with a margin, at no more than 400%.</summary>
public sealed class ViewportFitTests
{
    private readonly Viewport _viewport = new(new FakeTimeProvider());

    public ViewportFitTests() => _viewport.Resize(800, 600);

    [Fact]
    public void Fitting_an_empty_board_resets_the_view_to_no_pan_at_100_percent()
    {
        _viewport.Show(new BoardView(-3000, 450, 7f));

        _viewport.Fit(null);

        Assert.Equal(BoardView.Default, _viewport.View);
    }

    [Fact]
    public void The_content_is_centred_at_the_largest_zoom_that_leaves_an_80_pixel_margin_on_the_tighter_side()
    {
        _viewport.Fit(new Bounds(100, 100, 1000, 500));

        Assert.Equal(0.64f, _viewport.View.Scale);
        Near.Point((80f, 140f), _viewport.ToScreen((100f, 100f)));
        Near.Point((720f, 460f), _viewport.ToScreen((1100f, 600f)));
    }

    [Fact]
    public void The_margin_is_on_the_top_and_bottom_when_the_content_is_tall()
    {
        _viewport.Fit(new Bounds(-200, -1000, 100, 2200));

        Assert.Equal(0.2f, _viewport.View.Scale);
        Near.Point((390f, 80f), _viewport.ToScreen((-200f, -1000f)));
        Near.Point((410f, 520f), _viewport.ToScreen((-100f, 1200f)));
    }

    [Theory]
    [InlineData(10f, 10f)]
    [InlineData(160f, 110f)]
    [InlineData(0f, 0f)]
    public void Small_content_is_shown_at_no_more_than_400_percent(float width, float height)
    {
        _viewport.Fit(new Bounds(20, 30, width, height));

        Assert.Equal(4f, _viewport.View.Scale);
        Near.Point(_viewport.Middle, _viewport.ToScreen((20f + (width / 2), 30f + (height / 2))));
    }

    [Fact]
    public void Content_that_just_reaches_400_percent_fits_exactly_at_it()
    {
        _viewport.Fit(new Bounds(0, 0, 160, 50));

        Assert.Equal(4f, _viewport.View.Scale);
    }

    [Fact]
    public void Content_across_the_whole_workspace_is_shown_at_the_smallest_zoom()
    {
        _viewport.Fit(new Bounds(-50_000, -50_000, 100_000, 100_000));

        Assert.Equal(Viewport.MinScale, _viewport.View.Scale);
        Near.Point((0f, 0f), _viewport.ToBoard(_viewport.Middle));
    }

    [Fact]
    public void A_canvas_smaller_than_the_margins_fits_at_the_smallest_zoom()
    {
        _viewport.Resize(120, 120);

        _viewport.Fit(new Bounds(0, 0, 50, 50));

        Assert.Equal(Viewport.MinScale, _viewport.View.Scale);
    }
}
