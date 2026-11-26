using LocalWhiteboard.Editor.Viewing;
using Microsoft.Extensions.Time.Testing;

namespace LocalWhiteboard.Editor.Tests.Viewing;

/// <summary>The full-detail redraw that follows once a crowded view stops moving.</summary>
public sealed class RefineTimerTests : IDisposable
{
    private readonly FakeTimeProvider _clock = new();
    private readonly RefineTimer _timer;
    private int _refines;

    public RefineTimerTests()
    {
        _timer = new RefineTimer(_clock);
        _timer.Due += (_, _) => _refines++;
    }

    public void Dispose() => _timer.Dispose();

    [Fact]
    public void A_board_that_can_be_drawn_coarse_is_refined_once_310_ms_after_the_view_stops()
    {
        _timer.ViewChanged(1_501);

        _clock.Advance(TimeSpan.FromMilliseconds(309));
        Assert.Equal(0, _refines);

        _clock.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Equal(1, _refines);

        _clock.Advance(TimeSpan.FromSeconds(10));
        Assert.Equal(1, _refines);
    }

    [Fact]
    public void Each_change_to_the_view_starts_the_wait_again()
    {
        _timer.ViewChanged(1_501);
        _clock.Advance(TimeSpan.FromMilliseconds(300));
        _timer.ViewChanged(1_501);
        _clock.Advance(TimeSpan.FromMilliseconds(300));

        Assert.Equal(0, _refines);

        _clock.Advance(TimeSpan.FromMilliseconds(10));
        Assert.Equal(1, _refines);
    }

    [Fact]
    public void A_view_that_moves_again_after_a_refine_is_refined_again()
    {
        _timer.ViewChanged(1_501);
        _clock.Advance(TimeSpan.FromMilliseconds(310));
        _timer.ViewChanged(1_501);
        _clock.Advance(TimeSpan.FromMilliseconds(310));

        Assert.Equal(2, _refines);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1_500)]
    public void A_board_of_1500_objects_or_fewer_is_never_refined_because_nothing_was_drawn_coarse(int objectCount)
    {
        _timer.ViewChanged(objectCount);

        _clock.Advance(TimeSpan.FromSeconds(10));
        Assert.Equal(0, _refines);
    }

    [Fact]
    public void A_refine_still_waiting_when_the_timer_is_disposed_never_comes()
    {
        _timer.ViewChanged(1_501);

        _timer.Dispose();
        _clock.Advance(TimeSpan.FromSeconds(10));

        Assert.Equal(0, _refines);
    }

    [Fact]
    public void Disposing_a_timer_that_never_waited_is_harmless()
    {
        using var unused = new RefineTimer(_clock);
    }

    [Fact]
    public void The_timer_needs_a_clock()
    {
        Assert.Throws<ArgumentNullException>(() => new RefineTimer(null!));
    }
}
