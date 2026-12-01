using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Files;

/// <summary>A board's groups go into the file it is saved to, and come back when it is opened again.</summary>
public sealed class GroupFileTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    private DocumentSession Document => _harness.Session.Document;

    public void Dispose() => _harness.Dispose();

    [Fact]
    public async Task A_saved_board_opens_again_with_its_groups()
    {
        var group = GroupedBoard();

        await SaveUngroupAndReopenAsync();

        Assert.Equal([(group.Id, group.MemberIds)], _harness.Session.Board.Grouping.Groups.Select(opened => (opened.Id, opened.MemberIds)));
    }

    [Fact]
    public async Task Opening_a_board_with_groups_lets_a_click_pick_a_whole_group()
    {
        var group = GroupedBoard();
        await SaveUngroupAndReopenAsync();
        _harness.Session.SetTool(SelectTool.Instance);

        _harness.Click(120, 120);

        Assert.Equal([group.Id], _harness.Session.Selection);
    }

    /// <summary>Saves the board, ungroups it so the groups must come from the file, and opens the file again.</summary>
    private async Task SaveUngroupAndReopenAsync()
    {
        _harness.FileDialogs.SavePath = _harness.Folders.NewFile("saved", "Plan.localwhiteboard");
        Assert.True(await Document.SaveAsAsync());
        _harness.Session.Commands.Ungroup();
        Assert.True(Document.OpenFileAsync(_harness.FileDialogs.SavePath).IsCompletedSuccessfully);
    }

    private Group GroupedBoard()
    {
        var left = Boxes.Filled(100, 100, 50, 50);
        var right = Boxes.Filled(300, 100, 50, 50);
        _harness.SelectOnNewBoard(left, right);
        _harness.Session.Commands.Group();
        return _harness.Session.Board.Grouping.Groups.Single();
    }
}
