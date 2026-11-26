using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>
/// The cursor shows what a press will do: the gesture in progress decides it, then a held Space (a hand), then the tool.
/// </summary>
public sealed class CursorTests : IDisposable
{
    private readonly SessionHarness _harness = new();
    private readonly RecordingTool _tool = new();

    public CursorTests() => _harness.Session.SetTool(_tool);

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void With_nothing_pressed_the_cursor_is_the_tools()
    {
        Assert.Equal(CursorKind.Cross, _harness.Session.Cursor);
    }

    [Fact]
    public void The_Pan_tool_shows_a_hand_and_four_arrows_while_dragging()
    {
        _harness.Session.SetTool(PanTool.Instance);
        Assert.Equal(CursorKind.Hand, _harness.Session.Cursor);

        _harness.Session.PointerPressed(Press.Mouse(10, 10));
        Assert.Equal(CursorKind.Move, _harness.Session.Cursor);

        _harness.Session.PointerReleased(Press.Mouse(10, 10));
        Assert.Equal(CursorKind.Hand, _harness.Session.Cursor);
    }

    [Fact]
    public void A_gesture_shows_its_own_cursor_until_it_ends()
    {
        _harness.Session.PointerPressed(Press.Mouse(10, 10));
        Assert.Equal(CursorKind.Arrow, _harness.Session.Cursor);

        _harness.Session.PointerCanceled(Press.Mouse(10, 10));
        Assert.Equal(CursorKind.Cross, _harness.Session.Cursor);
    }

    [Fact]
    public void Holding_Space_shows_a_hand_until_it_comes_up()
    {
        _harness.Session.KeyDown(new KeyInput(Key.Space));
        Assert.Equal(CursorKind.Hand, _harness.Session.Cursor);

        _harness.Session.KeyUp(new KeyInput(Key.Space));
        Assert.Equal(CursorKind.Cross, _harness.Session.Cursor);
    }

    [Fact]
    public void A_gesture_in_progress_keeps_its_cursor_while_Space_is_held()
    {
        _harness.Session.PointerPressed(Press.Mouse(10, 10));
        _harness.Session.KeyDown(new KeyInput(Key.Space));

        Assert.Equal(CursorKind.Arrow, _harness.Session.Cursor);
    }

    [Fact]
    public void A_change_of_cursor_is_announced_once()
    {
        _harness.ForgetEvents();

        _harness.Session.KeyDown(new KeyInput(Key.Space));
        _harness.Session.KeyDown(new KeyInput(Key.Space));

        Assert.Equal(1, _harness.CursorChanges);
    }

    [Fact]
    public void Moves_that_keep_the_cursor_announce_nothing()
    {
        _harness.Session.PointerPressed(Press.Mouse(10, 10));
        _harness.ForgetEvents();

        _harness.Session.PointerMoved(Press.Mouse(20, 20));

        Assert.Equal(0, _harness.CursorChanges);
    }
}
