using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>The Pan tool: dragging moves the view by as far as the pointer moved since the press.</summary>
public sealed class PanToolTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public PanToolTests() => _harness.Session.SetTool(PanTool.Instance);

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void Dragging_pans_the_view_by_how_far_the_pointer_moved()
    {
        _harness.Session.PointerPressed(Press.Mouse(100, 100));
        _harness.Session.PointerMoved(Press.Mouse(130, 80));

        Assert.Equal(new BoardView(30, -20, 1), _harness.Session.Viewport.View);
    }

    [Fact]
    public void Each_move_is_measured_from_the_press_not_from_the_last_move()
    {
        _harness.Session.PointerPressed(Press.Mouse(100, 100));
        _harness.Session.PointerMoved(Press.Mouse(130, 80));
        _harness.Session.PointerMoved(Press.Mouse(110, 105));

        Assert.Equal(new BoardView(10, 5, 1), _harness.Session.Viewport.View);
    }

    [Fact]
    public void Panning_starts_from_wherever_the_view_already_was()
    {
        _harness.Session.Viewport.PanTo(-200, 50);

        _harness.Session.PointerPressed(Press.Pen(100, 100));
        _harness.Session.PointerMoved(Press.Pen(150, 100));

        Assert.Equal(new BoardView(-150, 50, 1), _harness.Session.Viewport.View);
    }

    [Fact]
    public void The_view_stays_where_panning_left_it_after_release_or_cancel()
    {
        _harness.Session.PointerPressed(Press.Mouse(100, 100));
        _harness.Session.PointerMoved(Press.Mouse(130, 80));
        _harness.Session.PointerReleased(Press.Mouse(130, 80));
        _harness.Session.PointerPressed(Press.Mouse(0, 0));
        _harness.Session.PointerMoved(Press.Mouse(10, 10));
        _harness.Session.PointerCanceled(Press.Mouse(10, 10));

        Assert.Equal(new BoardView(40, -10, 1), _harness.Session.Viewport.View);
    }

    [Fact]
    public void The_Pan_tool_pans_with_the_pen_eraser_end_too()
    {
        _harness.Session.PointerPressed(Press.Pen(100, 100) with { IsEraser = true });
        _harness.Session.PointerMoved(Press.Pen(100, 130) with { IsEraser = true });

        Assert.Equal(new BoardView(0, 30, 1), _harness.Session.Viewport.View);
    }
}
