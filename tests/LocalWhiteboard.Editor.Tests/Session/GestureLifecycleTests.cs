using LocalWhiteboard.Editor.Tests.Support;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>A press starts a gesture, and the moves, the release or a cancel go to that gesture until it ends.</summary>
public sealed class GestureLifecycleTests : IDisposable
{
    private readonly SessionHarness _harness = new();
    private readonly RecordingTool _tool = new();

    public GestureLifecycleTests() => _harness.Session.SetTool(_tool);

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void Moves_and_the_release_go_to_the_gesture_the_press_started()
    {
        _harness.Session.PointerPressed(Press.Mouse(10, 10));
        _harness.Session.PointerMoved(Press.Mouse(20, 20));
        _harness.Session.PointerMoved(Press.Mouse(30, 30));
        _harness.Session.PointerReleased(Press.Mouse(30, 30));

        var gesture = _tool.Gesture!;
        Assert.Equal([(20f, 20f), (30f, 30f)], gesture.Moves.Select(move => move.Position));
        Assert.Equal((30f, 30f), Assert.Single(gesture.Releases).Position);
        Assert.Equal(0, gesture.Cancels);
    }

    [Fact]
    public void After_the_release_moves_no_longer_reach_the_gesture()
    {
        _harness.Session.PointerPressed(Press.Mouse(10, 10));
        _harness.Session.PointerReleased(Press.Mouse(10, 10));
        _harness.Session.PointerMoved(Press.Mouse(20, 20));
        _harness.Session.PointerReleased(Press.Mouse(20, 20));

        Assert.Empty(_tool.Gesture!.Moves);
        Assert.Single(_tool.Gesture.Releases);
    }

    [Fact]
    public void A_cancel_drops_the_gesture_without_releasing_it()
    {
        _harness.Session.PointerPressed(Press.Pen(10, 10));
        _harness.Session.PointerCanceled(Press.Pen(10, 10));
        _harness.Session.PointerMoved(Press.Pen(20, 20));

        var gesture = _tool.Gesture!;
        Assert.Equal(1, gesture.Cancels);
        Assert.Empty(gesture.Releases);
        Assert.Empty(gesture.Moves);
    }

    [Fact]
    public void A_cancel_lets_the_next_press_start_a_new_gesture()
    {
        _harness.Session.PointerPressed(Press.Pen(10, 10));
        _harness.Session.PointerCanceled(Press.Pen(10, 10));
        _harness.Session.PointerPressed(Press.Pen(20, 20));

        Assert.Equal(2, _tool.Presses.Count);
    }

    [Fact]
    public void A_press_that_starts_no_gesture_leaves_moves_and_the_release_with_nowhere_to_go()
    {
        var tool = new RecordingTool(startsGesture: false);
        _harness.Session.SetTool(tool);
        _harness.Session.PointerPressed(Press.Mouse(10, 10));
        _harness.Session.PointerMoved(Press.Mouse(20, 20));
        _harness.Session.PointerReleased(Press.Mouse(20, 20));

        Assert.Single(tool.Presses);
        Assert.Null(tool.Gesture);
    }

    [Fact]
    public void Each_step_of_a_gesture_asks_for_a_redraw()
    {
        _harness.ForgetEvents();

        _harness.Session.PointerPressed(Press.Mouse(10, 10));
        _harness.Session.PointerMoved(Press.Mouse(20, 20));
        _harness.Session.PointerReleased(Press.Mouse(20, 20));

        Assert.Equal(3, _harness.Redraws);
    }

    [Fact]
    public void Hovering_with_nothing_pressed_does_not_ask_for_a_redraw()
    {
        _harness.ForgetEvents();

        _harness.Session.PointerMoved(Press.Mouse(20, 20, Input.PointerButtons.None));

        Assert.Equal(0, _harness.Redraws);
    }
}
