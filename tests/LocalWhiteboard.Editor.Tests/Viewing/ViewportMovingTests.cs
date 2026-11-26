using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Viewing;
using LocalWhiteboard.Persistence;
using Microsoft.Extensions.Time.Testing;

namespace LocalWhiteboard.Editor.Tests.Viewing;

/// <summary>Whether the view is moving: it is for a quarter of a second after each change.</summary>
public sealed class ViewportMovingTests
{
    private readonly FakeTimeProvider _clock = new();
    private readonly Viewport _viewport;
    private int _changes;

    public ViewportMovingTests()
    {
        _viewport = new Viewport(_clock);
        _viewport.Resize(800, 600);
        _viewport.Changed += (_, _) => _changes++;
    }

    public static TheoryData<string, Action<Viewport>> Changes => new()
    {
        { "zoom about a point", viewport => viewport.ZoomAt((10f, 10f), 2f) },
        { "zoom in", viewport => viewport.ZoomIn() },
        { "zoom out", viewport => viewport.ZoomOut() },
        { "reset", viewport => viewport.ResetZoom() },
        { "fit", viewport => viewport.Fit(null) },
        { "pan", viewport => viewport.PanTo(5f, 5f) },
        { "show a saved view", viewport => viewport.Show(BoardView.Default) },
        { "wheel", viewport => viewport.Wheel(new WheelInput((0f, 0f), 120, IsHorizontal: false, Modifiers.None)) },
        { "pinch", viewport => viewport.StartPinch((0f, 0f), (10f, 0f)).Move((0f, 0f), (20f, 0f)) },
        { "zoom past the limit", viewport => viewport.ZoomAt((10f, 10f), 1e9f) },
    };

    [Fact]
    public void A_new_view_is_not_moving()
    {
        Assert.False(_viewport.IsMoving);
    }

    [Theory]
    [MemberData(nameof(Changes))]
    public void Every_change_to_the_view_is_announced_and_makes_it_moving(string change, Action<Viewport> act)
    {
        ArgumentNullException.ThrowIfNull(act);

        act(_viewport);

        Assert.True(_viewport.IsMoving, change);
        Assert.Equal(1, _changes);
    }

    [Fact]
    public void The_view_stays_moving_until_a_quarter_of_a_second_after_the_last_change()
    {
        _viewport.ZoomIn();
        _clock.Advance(TimeSpan.FromMilliseconds(200));
        _viewport.ZoomIn();

        _clock.Advance(TimeSpan.FromMilliseconds(249));
        Assert.True(_viewport.IsMoving);

        _clock.Advance(TimeSpan.FromMilliseconds(1));
        Assert.False(_viewport.IsMoving);
    }

    [Fact]
    public void Resizing_the_canvas_is_not_a_change_to_the_view()
    {
        _viewport.Resize(300, 200);

        Assert.False(_viewport.IsMoving);
        Assert.Equal(0, _changes);
    }

    [Fact]
    public void The_view_needs_a_clock()
    {
        Assert.Throws<ArgumentNullException>(() => new Viewport(null!));
    }
}
