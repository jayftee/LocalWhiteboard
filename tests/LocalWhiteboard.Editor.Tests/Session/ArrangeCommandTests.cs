using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Selection;
using LocalWhiteboard.Editor.Tests.Support;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>
/// The stacking-order commands. <c>]</c> and <c>[</c> bring the selection to the front or send it to the back; Ctrl+] and
/// Ctrl+[ move it one step, past the nearest object it does not already pass. Each is one undo step.
/// </summary>
public sealed class ArrangeCommandTests : IDisposable
{
    private readonly SessionHarness _harness = new();
    private readonly BoardObject _a = Boxes.Filled(0, 0, 10, 10);
    private readonly BoardObject _b = Boxes.Filled(20, 0, 10, 10);
    private readonly BoardObject _c = Boxes.Filled(40, 0, 10, 10);
    private readonly BoardObject _d = Boxes.Filled(60, 0, 10, 10);
    private readonly BoardObject _e = Boxes.Filled(80, 0, 10, 10);

    public ArrangeCommandTests() => _harness.Session.Board.Reset([_a, _b, _c, _d, _e], TestBoards.NoAssets);

    public static TheoryData<string, Key, Modifiers> Keys => new()
    {
        { "front", Key.CloseBracket, Modifiers.None },
        { "back", Key.OpenBracket, Modifiers.None },
        { "forward", Key.CloseBracket, Modifiers.Control },
        { "backward", Key.OpenBracket, Modifiers.Control },
    };

    public void Dispose() => _harness.Dispose();

    [Theory]
    [MemberData(nameof(Keys))]
    public void Each_key_runs_its_command_as_one_undo_step(string command, Key key, Modifiers modifiers)
    {
        Select(_b, _d);

        Assert.True(_harness.Session.KeyDown(new KeyInput(key, modifiers)));

        Assert.Equal(Expected(command), _harness.Session.Board.Objects);
        _harness.Session.Board.Undo();
        Assert.Equal([_a, _b, _c, _d, _e], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void Shift_with_each_key_runs_the_same_command_as_without_it(string command, Key key, Modifiers modifiers)
    {
        Select(_b, _d);

        Assert.True(_harness.Session.KeyDown(new KeyInput(key, modifiers | Modifiers.Shift)));

        Assert.Equal(Expected(command), _harness.Session.Board.Objects);
    }

    [Theory]
    [InlineData("front")]
    [InlineData("back")]
    [InlineData("forward")]
    [InlineData("backward")]
    public void Each_button_runs_its_command_and_keeps_the_selection(string command)
    {
        Select(_b, _d);

        Button(command)(_harness.Session.Commands);

        Assert.Equal(Expected(command), _harness.Session.Board.Objects);
        Assert.Equal(new[] { _b.Id, _d.Id }.Order(), _harness.Session.Selection.Order());
    }

    [Fact]
    public void Bring_forward_moves_an_object_past_the_next_one_only()
    {
        Select(_b);

        _harness.Session.Commands.BringForward();

        Assert.Equal([_a, _c, _b, _d, _e], _harness.Session.Board.Objects);
    }

    [Fact]
    public void Bring_forward_moves_a_run_of_selected_objects_up_together()
    {
        Select(_b, _c);

        _harness.Session.Commands.BringForward();

        Assert.Equal([_a, _d, _b, _c, _e], _harness.Session.Board.Objects);
    }

    [Fact]
    public void Send_backward_moves_a_run_of_selected_objects_down_together()
    {
        Select(_c, _d);

        _harness.Session.Commands.SendBackward();

        Assert.Equal([_a, _c, _d, _b, _e], _harness.Session.Board.Objects);
    }

    [Theory]
    [InlineData("forward")]
    [InlineData("front")]
    public void Moving_up_what_is_already_on_top_commits_nothing_one_step_and_a_step_to_the_front(string command)
    {
        Select(_d, _e);

        Button(command)(_harness.Session.Commands);

        Assert.Equal([_a, _b, _c, _d, _e], _harness.Session.Board.Objects);
        Assert.Equal(command == "front", _harness.Session.Board.CanUndo);
    }

    [Fact]
    public void Sending_backward_what_is_already_at_the_bottom_commits_nothing()
    {
        Select(_a, _b);

        _harness.Session.Commands.SendBackward();

        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Theory]
    [InlineData("front")]
    [InlineData("back")]
    [InlineData("forward")]
    [InlineData("backward")]
    public void With_nothing_selected_nothing_is_committed(string command)
    {
        Button(command)(_harness.Session.Commands);

        Assert.False(_harness.Session.Board.CanUndo);
    }

    private static Action<SelectionCommands> Button(string command) => command switch
    {
        "front" => commands => commands.BringToFront(),
        "back" => commands => commands.SendToBack(),
        "forward" => commands => commands.BringForward(),
        _ => commands => commands.SendBackward(),
    };

    private BoardObject[] Expected(string command) => command switch
    {
        "front" => [_a, _c, _e, _b, _d],
        "back" => [_b, _d, _a, _c, _e],
        "forward" => [_a, _c, _b, _e, _d],
        _ => [_b, _a, _d, _c, _e],
    };

    private void Select(params BoardObject[] boardObjects)
    {
        foreach (var boardObject in boardObjects)
        {
            _harness.Session.Selection.Add(boardObject.Id);
        }
    }
}
