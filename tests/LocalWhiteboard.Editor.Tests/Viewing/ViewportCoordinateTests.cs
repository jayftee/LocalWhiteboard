using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Viewing;
using LocalWhiteboard.Persistence;
using Microsoft.Extensions.Time.Testing;

namespace LocalWhiteboard.Editor.Tests.Viewing;

/// <summary>Turning screen points into board points and back, and keeping the view on the workspace.</summary>
public sealed class ViewportCoordinateTests
{
    private readonly Viewport _viewport = new(new FakeTimeProvider());

    public ViewportCoordinateTests() => _viewport.Resize(800, 600);

    [Fact]
    public void A_new_view_is_at_100_percent_with_no_pan_so_screen_and_board_points_are_the_same()
    {
        Assert.Equal(BoardView.Default, _viewport.View);
        Assert.Equal(100, _viewport.ZoomPercent);
        Assert.Equal((120f, 45f), _viewport.ToBoard((120f, 45f)));
    }

    [Fact]
    public void A_screen_point_becomes_a_board_point_by_taking_off_the_pan_and_dividing_by_the_zoom()
    {
        _viewport.Show(new BoardView(200, 100, 2));

        Assert.Equal((100f, 100f), _viewport.ToBoard((400f, 300f)));
        Assert.Equal((-100f, -50f), _viewport.ToBoard((0f, 0f)));
    }

    [Fact]
    public void A_board_point_becomes_a_screen_point_the_opposite_way()
    {
        _viewport.Show(new BoardView(200, 100, 2));

        Assert.Equal((400f, 300f), _viewport.ToScreen((100f, 100f)));
    }

    [Theory]
    [InlineData(1e7f, 300f, 50_000f, 300f)]
    [InlineData(-1e7f, 300f, -50_000f, 300f)]
    [InlineData(300f, 1e7f, 300f, 50_000f)]
    [InlineData(300f, -1e7f, 300f, -50_000f)]
    [InlineData(50_000f, -50_000f, 50_000f, -50_000f)]
    public void A_board_point_past_the_workspace_edge_is_pulled_back_onto_the_edge(float screenX, float screenY, float boardX, float boardY)
    {
        Assert.Equal((boardX, boardY), _viewport.ToBoard((screenX, screenY)));
    }

    [Fact]
    public void The_visible_area_is_the_part_of_the_board_the_canvas_shows_even_beyond_the_workspace()
    {
        _viewport.Show(new BoardView(200, 100, 2));

        Assert.Equal(new Bounds(-100, -50, 400, 300), _viewport.VisibleArea);
    }

    [Fact]
    public void The_middle_of_the_canvas_is_half_its_size()
    {
        Assert.Equal((400f, 300f), _viewport.Middle);
    }

    [Fact]
    public void A_view_inside_the_workspace_is_left_exactly_where_it_is_put()
    {
        _viewport.PanTo(-1234.5f, 678.25f);

        Assert.Equal(new BoardView(-1234.5f, 678.25f, 1f), _viewport.View);
    }

    [Theory]
    [InlineData(-100_000f, 0f, -49_600f, 0f)]
    [InlineData(100_000f, 0f, 50_400f, 0f)]
    [InlineData(0f, -100_000f, 0f, -49_700f)]
    [InlineData(0f, 100_000f, 0f, 50_300f)]
    public void The_view_cannot_take_the_middle_of_the_window_past_the_workspace_edge(float panX, float panY, float clampedX, float clampedY)
    {
        _viewport.PanTo(panX, panY);

        Assert.Equal(new BoardView(clampedX, clampedY, 1f), _viewport.View);
        var (middleX, middleY) = _viewport.ToBoard(_viewport.Middle);
        Assert.InRange(middleX, -50_000f, 50_000f);
        Assert.InRange(middleY, -50_000f, 50_000f);
    }

    [Fact]
    public void The_middle_of_the_window_may_sit_exactly_on_the_workspace_edge()
    {
        _viewport.PanTo(-49_600f, 50_300f);

        Assert.Equal(new BoardView(-49_600f, 50_300f, 1f), _viewport.View);
    }

    [Fact]
    public void The_clamp_scales_with_the_zoom()
    {
        _viewport.Show(new BoardView(-1e9f, 0f, 0.5f));

        Near.Point((50_000f, 600f), _viewport.ToBoard(_viewport.Middle));
        Assert.Equal(400f - (50_000f * 0.5f), _viewport.View.PanX);
    }

    [Fact]
    public void Showing_a_saved_view_restores_its_pan_and_zoom()
    {
        _viewport.Show(new BoardView(-35.5f, 12f, 1.75f));

        Assert.Equal(new BoardView(-35.5f, 12f, 1.75f), _viewport.View);
        Assert.Equal(175, _viewport.ZoomPercent);
    }

    [Fact]
    public void Resizing_the_canvas_does_not_move_the_view()
    {
        _viewport.PanTo(-49_600f, 0f);

        _viewport.Resize(200, 100);

        Assert.Equal(new BoardView(-49_600f, 0f, 1f), _viewport.View);
        Assert.Equal((100f, 50f), _viewport.Middle);
    }
}
