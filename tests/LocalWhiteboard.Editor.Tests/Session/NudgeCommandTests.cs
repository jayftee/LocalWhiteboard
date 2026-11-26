using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Tests.Support;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>
/// The arrow keys nudge the selection 1 unit, or 10 with Shift. A run of nudges is one undo step, and a nudge that would reach
/// past the workspace edge is refused with an informational notice.
/// </summary>
public sealed class NudgeCommandTests : IDisposable
{
    private const string EdgeNotice = "That is the edge of the workspace.";

    private readonly SessionHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Theory]
    [InlineData(Key.Left, Modifiers.None, 99, 100)]
    [InlineData(Key.Right, Modifiers.None, 101, 100)]
    [InlineData(Key.Up, Modifiers.None, 100, 99)]
    [InlineData(Key.Down, Modifiers.None, 100, 101)]
    [InlineData(Key.Left, Modifiers.Shift, 90, 100)]
    [InlineData(Key.Right, Modifiers.Shift, 110, 100)]
    [InlineData(Key.Up, Modifiers.Shift, 100, 90)]
    [InlineData(Key.Down, Modifiers.Shift, 100, 110)]
    public void An_arrow_moves_the_selection_1_unit_or_10_with_Shift(Key key, Modifiers modifiers, float left, float top)
    {
        var box = PutAndSelect(Boxes.Filled(100, 100, 50, 50));

        Assert.True(_harness.Session.KeyDown(new KeyInput(key, modifiers)));

        var nudged = Assert.Single(_harness.Session.Board.Objects);
        Assert.Equal(new Bounds(left, top, 50, 50), nudged.Bounds);
        Assert.Equal(box.Id, nudged.Id);
        Assert.Equal([box.Id], _harness.Session.Selection);
    }

    [Fact]
    public void Only_the_selected_objects_move()
    {
        var other = Boxes.Filled(300, 300, 10, 10);
        _harness.Session.Board.Reset([other, Boxes.Filled(100, 100, 50, 50)], TestBoards.NoAssets);
        _harness.Session.Selection.Add(_harness.Session.Board.Objects[1].Id);

        _harness.Session.KeyDown(new KeyInput(Key.Right));

        Assert.Same(other, _harness.Session.Board.Objects[0]);
        Assert.Equal(new Bounds(101, 100, 50, 50), _harness.Session.Board.Objects[1].Bounds);
    }

    [Fact]
    public void A_run_of_nudges_is_one_undo_step()
    {
        var box = PutAndSelect(Boxes.Filled(100, 100, 50, 50));

        _harness.Session.KeyDown(new KeyInput(Key.Right));
        _harness.Session.KeyDown(new KeyInput(Key.Right, Modifiers.Shift));
        _harness.Session.KeyDown(new KeyInput(Key.Down));

        Assert.Equal(new Bounds(111, 101, 50, 50), Assert.Single(_harness.Session.Board.Objects).Bounds);
        _harness.Session.Board.Undo();
        Assert.Equal([box], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void The_command_nudges_by_the_amount_it_is_given()
    {
        PutAndSelect(Boxes.Filled(100, 100, 50, 50));

        _harness.Session.Commands.Nudge(-5, 7);

        Assert.Equal(new Bounds(95, 107, 50, 50), Assert.Single(_harness.Session.Board.Objects).Bounds);
    }

    [Fact]
    public void A_nudge_past_the_workspace_edge_is_refused_with_a_notice_to_pay_attention_to()
    {
        var edge = BoardLimits.WorkspaceExtent;
        var box = PutAndSelect(Boxes.Filled(edge - 55, 0, 50, 50));

        _harness.Session.KeyDown(new KeyInput(Key.Right, Modifiers.Shift));

        Assert.Equal([box], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
        Assert.Equal([(EdgeNotice, NoticeSeverity.Attention)], _harness.Notifier.Notices);
    }

    [Fact]
    public void A_nudge_that_ends_exactly_on_the_edge_is_allowed()
    {
        var edge = BoardLimits.WorkspaceExtent;
        PutAndSelect(Boxes.Filled(edge - 60, 0, 50, 50));

        _harness.Session.KeyDown(new KeyInput(Key.Right, Modifiers.Shift));

        Assert.Equal(edge, Assert.Single(_harness.Session.Board.Objects).Bounds.Right);
        Assert.Empty(_harness.Notifier.Notices);
    }

    [Fact]
    public void With_nothing_selected_an_arrow_commits_nothing()
    {
        _harness.Session.Board.Reset([Boxes.Filled(100, 100, 50, 50)], TestBoards.NoAssets);

        _harness.Session.KeyDown(new KeyInput(Key.Left));

        Assert.False(_harness.Session.Board.CanUndo);
        Assert.Empty(_harness.Notifier.Notices);
    }

    [Fact]
    public void Ctrl_Down_does_not_nudge_as_Ctrl_with_an_arrow_never_nudges()
    {
        PutAndSelect(Boxes.Filled(100, 100, 50, 50));

        Assert.False(_harness.Session.KeyDown(new KeyInput(Key.Down, Modifiers.Control)));
        Assert.False(_harness.Session.Board.CanUndo);
    }

    private BoardObject PutAndSelect(BoardObject boardObject)
    {
        _harness.Session.Board.Reset([boardObject], TestBoards.NoAssets);
        _harness.Session.Selection.Add(boardObject.Id);
        return boardObject;
    }
}
