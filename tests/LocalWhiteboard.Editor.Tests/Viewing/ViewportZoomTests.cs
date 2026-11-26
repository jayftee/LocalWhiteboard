using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Viewing;
using LocalWhiteboard.Persistence;
using Microsoft.Extensions.Time.Testing;

namespace LocalWhiteboard.Editor.Tests.Viewing;

/// <summary>Zooming about a point, the zoom buttons, and the mouse wheel.</summary>
public sealed class ViewportZoomTests
{
    private readonly Viewport _viewport = new(new FakeTimeProvider());

    public ViewportZoomTests() => _viewport.Resize(800, 600);

    [Fact]
    public void Zooming_about_a_screen_point_keeps_the_board_point_under_it_where_it_is()
    {
        _viewport.Show(new BoardView(30, -20, 1.5f));
        var before = _viewport.ToBoard((100f, 200f));

        _viewport.ZoomAt((100f, 200f), 2f);

        Assert.Equal(3f, _viewport.View.Scale);
        Near.Point(before, _viewport.ToBoard((100f, 200f)));
    }

    [Theory]
    [InlineData(20f, 20f, 2000)]
    [InlineData(1e6f, 20f, 2000)]
    [InlineData(0.005f, 0.005f, 0)]
    [InlineData(1e-6f, 0.005f, 0)]
    public void The_zoom_stops_at_half_a_percent_and_at_2000_percent_and_half_a_percent_shows_as_0(float factor, float scale, int percent)
    {
        _viewport.ZoomAt((400f, 300f), factor);

        Assert.Equal(scale, _viewport.View.Scale);
        Assert.Equal(percent, _viewport.ZoomPercent);
    }

    [Fact]
    public void The_zoom_limits_are_half_a_percent_and_twenty_times()
    {
        Assert.Equal(0.005f, Viewport.MinScale);
        Assert.Equal(20f, Viewport.MaxScale);
    }

    [Fact]
    public void A_zoom_cut_short_by_the_limit_still_keeps_the_point_under_the_pointer_where_it_is()
    {
        _viewport.Show(new BoardView(0, 0, 16f));
        var before = _viewport.ToBoard((100f, 200f));

        _viewport.ZoomAt((100f, 200f), 4f);

        Assert.Equal(20f, _viewport.View.Scale);
        Near.Point(before, _viewport.ToBoard((100f, 200f)));
    }

    [Fact]
    public void Zoom_in_and_zoom_out_go_by_a_quarter_about_the_middle_of_the_canvas()
    {
        var middle = _viewport.ToBoard(_viewport.Middle);

        _viewport.ZoomIn();
        Assert.Equal(125, _viewport.ZoomPercent);
        Near.Point(middle, _viewport.ToBoard(_viewport.Middle));

        _viewport.ZoomOut();
        _viewport.ZoomOut();
        Assert.Equal(80, _viewport.ZoomPercent);
        Near.Point(middle, _viewport.ToBoard(_viewport.Middle));
    }

    [Fact]
    public void Reset_goes_back_to_100_percent_keeping_what_is_in_the_middle_of_the_canvas()
    {
        _viewport.Show(new BoardView(-500, 250, 3.7f));
        var middle = _viewport.ToBoard(_viewport.Middle);

        _viewport.ResetZoom();

        Near.Equal(1f, _viewport.View.Scale);
        Near.Point(middle, _viewport.ToBoard(_viewport.Middle));
    }

    [Theory]
    [InlineData(120)]
    [InlineData(-120)]
    [InlineData(-360)]
    public void The_wheel_zooms_about_the_pointer_by_a_factor_that_grows_with_how_far_it_turns(int delta)
    {
        var before = _viewport.ToBoard((150f, 450f));

        _viewport.Wheel(new WheelInput((150f, 450f), delta, IsHorizontal: false, Modifiers.None));

        Near.Equal(MathF.Exp(delta * 0.0015f), _viewport.View.Scale);
        Near.Point(before, _viewport.ToBoard((150f, 450f)));
    }

    [Fact]
    public void One_notch_of_the_wheel_zooms_in_by_about_a_fifth()
    {
        _viewport.Wheel(new WheelInput((400f, 300f), 120, IsHorizontal: false, Modifiers.None));

        Assert.Equal(120, _viewport.ZoomPercent);
    }

    [Fact]
    public void Control_with_the_wheel_still_zooms()
    {
        _viewport.Wheel(new WheelInput((400f, 300f), 120, IsHorizontal: false, Modifiers.Control));

        Assert.Equal(120, _viewport.ZoomPercent);
    }

    [Fact]
    public void Shift_with_the_wheel_scrolls_sideways_by_the_wheel_amount()
    {
        _viewport.Wheel(new WheelInput((10f, 10f), 120, IsHorizontal: false, Modifiers.Shift));

        Assert.Equal(new BoardView(120, 0, 1), _viewport.View);
    }

    [Fact]
    public void Alt_with_the_wheel_scrolls_up_and_down_by_the_wheel_amount()
    {
        _viewport.Wheel(new WheelInput((10f, 10f), -240, IsHorizontal: false, Modifiers.Alt));

        Assert.Equal(new BoardView(0, -240, 1), _viewport.View);
    }

    [Fact]
    public void Shift_wins_over_alt_on_the_wheel()
    {
        _viewport.Wheel(new WheelInput((10f, 10f), 120, IsHorizontal: false, Modifiers.Shift | Modifiers.Alt));

        Assert.Equal(new BoardView(120, 0, 1), _viewport.View);
    }

    [Theory]
    [InlineData(Modifiers.None)]
    [InlineData(Modifiers.Shift)]
    [InlineData(Modifiers.Alt)]
    public void The_horizontal_wheel_scrolls_sideways_the_opposite_way_to_shift_whatever_the_keys(Modifiers modifiers)
    {
        _viewport.Wheel(new WheelInput((10f, 10f), 120, IsHorizontal: true, modifiers));

        Assert.Equal(new BoardView(-120, 0, 1), _viewport.View);
    }

    [Fact]
    public void Wheel_scrolling_stops_at_the_workspace_edge()
    {
        for (var notch = 0; notch < 1_000; notch++)
        {
            _viewport.Wheel(new WheelInput((10f, 10f), 120, IsHorizontal: false, Modifiers.Shift));
        }

        Assert.Equal(-50_000f, _viewport.ToBoard(_viewport.Middle).X);
    }
}
