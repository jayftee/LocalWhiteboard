using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Viewing;
using LocalWhiteboard.Persistence;
using Microsoft.Extensions.Time.Testing;

namespace LocalWhiteboard.Editor.Tests.Viewing;

/// <summary>A two-finger pinch: it zooms with the spread of the fingers and pans with their midpoint.</summary>
public sealed class PinchTests
{
    private readonly Viewport _viewport = new(new FakeTimeProvider());

    public PinchTests()
    {
        _viewport.Resize(800, 600);
        _viewport.Show(new BoardView(50, -30, 1.5f));
    }

    [Fact]
    public void Spreading_the_fingers_to_twice_as_far_apart_doubles_the_zoom_about_their_midpoint()
    {
        var underMidpoint = _viewport.ToBoard((300f, 300f));
        var pinch = _viewport.StartPinch((250f, 300f), (350f, 300f));

        pinch.Move((200f, 300f), (400f, 300f));

        Assert.Equal(3f, _viewport.View.Scale);
        Near.Point(underMidpoint, _viewport.ToBoard((300f, 300f)));
    }

    [Fact]
    public void Moving_both_fingers_together_pans_the_board_with_them_at_the_same_zoom()
    {
        var pinch = _viewport.StartPinch((250f, 300f), (350f, 300f));

        pinch.Move((290f, 240f), (390f, 240f));

        Assert.Equal(new BoardView(90, -90, 1.5f), _viewport.View);
    }

    [Fact]
    public void The_board_point_first_under_the_fingers_follows_their_midpoint_as_they_pinch_and_move()
    {
        var underMidpoint = _viewport.ToBoard((300f, 300f));
        var pinch = _viewport.StartPinch((250f, 300f), (350f, 300f));

        pinch.Move((500f, 100f), (520f, 100f));

        Near.Equal(0.3f, _viewport.View.Scale);
        Near.Point(underMidpoint, _viewport.ToBoard((510f, 100f)));
    }

    [Fact]
    public void Each_move_is_measured_from_where_the_pinch_started_so_returning_the_fingers_returns_the_view()
    {
        var pinch = _viewport.StartPinch((250f, 300f), (350f, 300f));

        pinch.Move((100f, 100f), (700f, 500f));
        pinch.Move((250f, 300f), (350f, 300f));

        Assert.Equal(new BoardView(50, -30, 1.5f), _viewport.View);
    }

    [Fact]
    public void A_pinch_stops_at_the_largest_zoom()
    {
        var pinch = _viewport.StartPinch((250f, 300f), (350f, 300f));

        pinch.Move((0f, 300f), (1_000_000f, 300f));

        Assert.Equal(Viewport.MaxScale, _viewport.View.Scale);
    }

    [Fact]
    public void A_pinch_stops_at_the_smallest_zoom()
    {
        var pinch = _viewport.StartPinch((0f, 300f), (1_000f, 300f));

        pinch.Move((300f, 300f), (301f, 300f));

        Assert.Equal(Viewport.MinScale, _viewport.View.Scale);
    }

    [Fact]
    public void Fingers_that_start_on_the_same_spot_count_as_one_pixel_apart()
    {
        var pinch = _viewport.StartPinch((300f, 300f), (300f, 300f));

        pinch.Move((295f, 300f), (305f, 300f));

        Assert.Equal(15f, _viewport.View.Scale);
    }

    [Fact]
    public void A_pinch_cannot_take_the_middle_of_the_window_past_the_workspace_edge()
    {
        var pinch = _viewport.StartPinch((250f, 300f), (350f, 300f));

        pinch.Move((1e8f, 300f), (1e8f + 100f, 300f));

        Assert.Equal(-50_000f, _viewport.ToBoard(_viewport.Middle).X, 0.01f);
    }
}
