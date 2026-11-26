using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Tests.Support;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>Ctrl+D and the Duplicate button copy the selection 24 units down and right, and select the copies.</summary>
public sealed class DuplicateCommandTests : IDisposable
{
    private const string EdgeNotice = "That would put something past the edge of the workspace.";

    private readonly SessionHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void Ctrl_D_copies_the_selection_24_units_on_selects_the_copies_and_keeps_the_originals()
    {
        var others = Boxes.Filled(500, 500, 10, 10);
        var first = Boxes.Filled(100, 100, 50, 50);
        var second = Boxes.Filled(300, 100, 20, 20);
        PutAndSelect([others, first, second], first, second);

        Assert.True(_harness.Session.KeyDown(new KeyInput(Key.D, Modifiers.Control)));

        var objects = _harness.Session.Board.Objects;
        Assert.Equal(5, objects.Count);
        Assert.Equal([others, first, second], objects.Take(3));
        Assert.Equal([new Bounds(124, 124, 50, 50), new Bounds(324, 124, 20, 20)], objects.Skip(3).Select(copy => copy.Bounds));
        Assert.DoesNotContain(objects[3].Id, new[] { first.Id, second.Id });
        Assert.DoesNotContain(objects[4].Id, new[] { first.Id, second.Id });
        Assert.Equal(objects.Skip(3).Select(copy => copy.Id).Order(), _harness.Session.Selection.Order());
    }

    [Fact]
    public void The_button_duplicates_as_one_undo_step()
    {
        var box = Boxes.Filled(100, 100, 50, 50);
        PutAndSelect([box], box);

        _harness.Session.Commands.Duplicate();

        Assert.Equal(2, _harness.Session.Board.Objects.Count);
        _harness.Session.Board.Undo();
        Assert.Equal([box], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Theory]
    [InlineData("key")]
    [InlineData("button")]
    public void A_copy_that_would_reach_past_the_workspace_edge_is_refused_with_a_notice(string via)
    {
        var edge = BoardLimits.WorkspaceExtent;
        var box = Boxes.Filled(edge - 40, 0, 30, 30);
        PutAndSelect([box], box);

        Duplicate(via);

        Assert.Equal([box], _harness.Session.Board.Objects);
        Assert.Equal([box.Id], _harness.Session.Selection);
        Assert.Equal([(EdgeNotice, NoticeSeverity.Warning)], _harness.Notifier.Notices);
    }

    [Theory]
    [InlineData("key")]
    [InlineData("button")]
    public void On_a_full_board_it_is_refused_with_the_boards_notice_and_the_selection_stays(string via)
    {
        var box = Boxes.Filled(100, 200, 50, 50);
        PutAndSelect([.. TestBoards.Dots(BoardLimits.MaxObjects - 1), box], box);

        Duplicate(via);

        Assert.Equal(BoardLimits.MaxObjects, _harness.Session.Board.Objects.Count);
        Assert.Equal([box.Id], _harness.Session.Selection);
        var notice = Assert.Single(_harness.Notifier.Notices);
        Assert.StartsWith("This board is full", notice.Message, StringComparison.Ordinal);
        Assert.Equal(NoticeSeverity.Warning, notice.Severity);
    }

    [Fact]
    public void With_nothing_selected_it_does_nothing()
    {
        _harness.Session.Board.Reset([Boxes.Filled(100, 100, 50, 50)], TestBoards.NoAssets);

        _harness.Session.Commands.Duplicate();

        Assert.Single(_harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
        Assert.Empty(_harness.Notifier.Notices);
    }

    private void Duplicate(string via)
    {
        if (via == "key")
        {
            _harness.Session.KeyDown(new KeyInput(Key.D, Modifiers.Control));
        }
        else
        {
            _harness.Session.Commands.Duplicate();
        }
    }

    private void PutAndSelect(BoardObject[] objects, params BoardObject[] selectedObjects)
    {
        _harness.Session.Board.Reset(objects, TestBoards.NoAssets);
        foreach (var boardObject in selectedObjects)
        {
            _harness.Session.Selection.Add(boardObject.Id);
        }
    }
}
