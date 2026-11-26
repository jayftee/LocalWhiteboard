using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>Delete and Backspace, and the Delete button, remove the selection as one undo step.</summary>
public sealed class DeleteCommandTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public DeleteCommandTests() => _harness.Session.SetTool(SelectTool.Instance);

    public void Dispose() => _harness.Dispose();

    [Theory]
    [InlineData(Key.Delete)]
    [InlineData(Key.Backspace)]
    public void The_key_removes_the_selection_and_keeps_the_rest(Key key)
    {
        var (kept, removed) = PutTwoAndSelectSecond();

        Assert.True(_harness.Session.KeyDown(new KeyInput(key)));

        Assert.Equal([kept], _harness.Session.Board.Objects);
        Assert.Empty(_harness.Session.Selection);
        _harness.Session.Board.Undo();
        Assert.Equal([kept, removed], _harness.Session.Board.Objects);
    }

    [Fact]
    public void The_button_removes_the_selection_as_one_undo_step()
    {
        var (kept, removed) = PutTwoAndSelectSecond();

        _harness.Session.Commands.Delete();

        Assert.Equal([kept], _harness.Session.Board.Objects);
        _harness.Session.Board.Undo();
        Assert.Equal([kept, removed], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void With_nothing_selected_it_commits_nothing()
    {
        _harness.Session.Board.Reset([Boxes.Filled(100, 100, 50, 50)], TestBoards.NoAssets);

        _harness.Session.KeyDown(new KeyInput(Key.Delete));

        Assert.Single(_harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    private (BoardObject Kept, BoardObject Removed) PutTwoAndSelectSecond()
    {
        BoardObject kept = Boxes.Filled(100, 100, 50, 50);
        BoardObject removed = Boxes.Filled(300, 100, 50, 50);
        _harness.Session.Board.Reset([kept, removed], TestBoards.NoAssets);
        _harness.Click(320, 120);
        return (kept, removed);
    }
}
