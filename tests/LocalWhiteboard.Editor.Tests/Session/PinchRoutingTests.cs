using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>A second finger cancels the gesture the first one started, and the two fingers pinch the view instead.</summary>
public sealed class PinchRoutingTests : IDisposable
{
    private readonly SessionHarness _harness = new();
    private readonly RecordingTool _tool = new();

    public PinchRoutingTests() => _harness.Session.SetTool(_tool);

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void A_second_finger_cancels_the_gesture_of_the_first()
    {
        _harness.Session.PointerPressed(Press.Touch(1, 100, 100));
        _harness.Session.PointerPressed(Press.Touch(2, 200, 100));

        Assert.Single(_tool.Presses);
        Assert.Equal(1, _tool.Gesture!.Cancels);
    }

    [Fact]
    public void Spreading_two_fingers_to_twice_as_far_apart_doubles_the_zoom_about_their_midpoint()
    {
        _harness.Session.PointerPressed(Press.Touch(1, 100, 100));
        _harness.Session.PointerPressed(Press.Touch(2, 200, 100));

        _harness.Session.PointerMoved(Press.Touch(1, 50, 100));
        _harness.Session.PointerMoved(Press.Touch(2, 250, 100));

        Assert.Equal(new BoardView(-150, -100, 2), _harness.Session.Viewport.View);
        Assert.Empty(_tool.Gesture!.Moves);
    }

    [Fact]
    public void Moving_both_fingers_together_pans()
    {
        _harness.Session.PointerPressed(Press.Touch(1, 100, 100));
        _harness.Session.PointerPressed(Press.Touch(2, 200, 100));

        _harness.Session.PointerMoved(Press.Touch(1, 130, 110));
        _harness.Session.PointerMoved(Press.Touch(2, 230, 110));

        Assert.Equal(new BoardView(30, 10, 1), _harness.Session.Viewport.View);
    }

    [Fact]
    public void The_pinch_ends_when_a_finger_lifts_and_the_other_finger_then_moves_nothing()
    {
        _harness.Session.PointerPressed(Press.Touch(1, 100, 100));
        _harness.Session.PointerPressed(Press.Touch(2, 200, 100));
        _harness.Session.PointerReleased(Press.Touch(2, 200, 100));

        _harness.Session.PointerMoved(Press.Touch(1, 0, 0));

        Assert.Equal(BoardView.Default, _harness.Session.Viewport.View);
        Assert.Empty(_tool.Gesture!.Moves);
        Assert.Empty(_tool.Gesture.Releases);
    }

    [Fact]
    public void After_a_pinch_a_new_single_touch_reaches_the_tool_again()
    {
        _harness.Session.PointerPressed(Press.Touch(1, 100, 100));
        _harness.Session.PointerPressed(Press.Touch(2, 200, 100));
        _harness.Session.PointerReleased(Press.Touch(2, 200, 100));
        _harness.Session.PointerReleased(Press.Touch(1, 100, 100));

        _harness.Session.PointerPressed(Press.Touch(3, 100, 100));

        Assert.Equal(2, _tool.Presses.Count);
    }

    [Fact]
    public void A_cancelled_finger_ends_the_pinch()
    {
        _harness.Session.PointerPressed(Press.Touch(1, 100, 100));
        _harness.Session.PointerPressed(Press.Touch(2, 200, 100));
        _harness.Session.PointerCanceled(Press.Touch(2, 200, 100));
        _harness.Session.PointerReleased(Press.Touch(1, 100, 100));

        _harness.Session.PointerPressed(Press.Touch(3, 100, 100));
        _harness.Session.PointerMoved(Press.Touch(3, 120, 100));

        Assert.Single(_tool.Gesture!.Moves);
    }

    [Fact]
    public void A_mouse_moving_during_a_pinch_moves_nothing()
    {
        _harness.Session.PointerPressed(Press.Touch(1, 100, 100));
        _harness.Session.PointerPressed(Press.Touch(2, 200, 100));
        _harness.Session.PointerPressed(Press.Mouse(0, 0));

        _harness.Session.PointerMoved(Press.Mouse(50, 50));

        Assert.Equal(BoardView.Default, _harness.Session.Viewport.View);
        Assert.Single(_tool.Presses);
    }
}
