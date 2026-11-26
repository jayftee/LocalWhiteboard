using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>Which tool a press goes to: the active tool, unless the button, Space or the pen's eraser end say otherwise.</summary>
public sealed class PressRoutingTests : IDisposable
{
    private readonly SessionHarness _harness = new();
    private readonly RecordingTool _tool = new();

    public PressRoutingTests() => _harness.Session.SetTool(_tool);

    public static TheoryData<string, PointerInput> Contacts => new()
    {
        { "left mouse button", Press.Mouse(10, 10) },
        { "pen tip", Press.Pen(10, 10) },
        { "finger", Press.Touch(1, 10, 10) },
    };

    public static TheoryData<string, PointerInput> NonContacts => new()
    {
        { "right mouse button", Press.Mouse(10, 10, PointerButtons.Right) },
        { "right and left mouse buttons together", Press.Mouse(10, 10, PointerButtons.Right | PointerButtons.Left) },
        { "right pen barrel button", Press.Pen(10, 10) with { Buttons = PointerButtons.Right } },
        { "mouse with no button down", Press.Mouse(10, 10, PointerButtons.None) },
    };

    public void Dispose() => _harness.Dispose();

    [Theory]
    [MemberData(nameof(Contacts))]
    public void A_contact_press_goes_to_the_active_tool(string contact, PointerInput press)
    {
        _harness.Session.PointerPressed(press);

        Assert.True(press == Assert.Single(_tool.Presses), contact);
    }

    [Theory]
    [MemberData(nameof(NonContacts))]
    public void A_press_that_is_not_a_contact_does_not_reach_the_active_tool(string nonContact, PointerInput press)
    {
        _harness.ForgetEvents();

        _harness.Session.PointerPressed(press);

        Assert.True(_tool.Presses.Count == 0, nonContact);
        Assert.True(_harness.Redraws == 0, nonContact);
    }

    [Fact]
    public void The_middle_button_pans_whatever_the_tool()
    {
        _harness.Session.PointerPressed(Press.Mouse(100, 100, PointerButtons.Middle));
        _harness.Session.PointerMoved(Press.Mouse(110, 140, PointerButtons.Middle));

        Assert.Empty(_tool.Presses);
        Assert.Equal(new BoardView(10, 40, 1), _harness.Session.Viewport.View);
    }

    [Fact]
    public void Holding_Space_pans_whatever_the_tool()
    {
        _harness.Session.KeyDown(new KeyInput(Key.Space));

        _harness.Session.PointerPressed(Press.Pen(100, 100));
        _harness.Session.PointerMoved(Press.Pen(90, 120));

        Assert.Empty(_tool.Presses);
        Assert.Equal(new BoardView(-10, 20, 1), _harness.Session.Viewport.View);
    }

    [Fact]
    public void Holding_Space_pans_even_with_the_pen_eraser_end()
    {
        _harness.Session.KeyDown(new KeyInput(Key.Space));

        _harness.Session.PointerPressed(Press.Pen(100, 100) with { IsEraser = true });
        _harness.Session.PointerMoved(Press.Pen(90, 120) with { IsEraser = true });

        Assert.Equal(new BoardView(-10, 20, 1), _harness.Session.Viewport.View);
    }

    [Fact]
    public void Letting_go_of_Space_gives_presses_back_to_the_active_tool()
    {
        _harness.Session.KeyDown(new KeyInput(Key.Space));
        _harness.Session.KeyUp(new KeyInput(Key.Space));

        _harness.Session.PointerPressed(Press.Mouse(10, 10));

        Assert.Single(_tool.Presses);
    }

    [Fact]
    public void A_second_pointer_while_one_is_down_is_ignored()
    {
        _harness.Session.PointerPressed(Press.Mouse(10, 10));
        _harness.Session.PointerPressed(Press.Pen(20, 20));

        Assert.Single(_tool.Presses);
        Assert.Equal(0, _tool.Gesture!.Cancels);
    }

    [Fact]
    public void A_pointer_can_press_again_after_it_came_up()
    {
        _harness.Session.PointerPressed(Press.Mouse(10, 10));
        _harness.Session.PointerReleased(Press.Mouse(10, 10));
        _harness.Session.PointerPressed(Press.Mouse(20, 20));

        Assert.Equal(2, _tool.Presses.Count);
    }
}
