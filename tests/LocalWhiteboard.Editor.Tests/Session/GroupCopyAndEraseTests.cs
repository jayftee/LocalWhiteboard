using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>
/// Groups stay whole through the commands that remove or copy: Delete, Cut and the eraser remove a whole group, and
/// Duplicate, Copy and Paste, and Ctrl+drag make a new group of new members.
/// </summary>
public sealed class GroupCopyAndEraseTests : IDisposable
{
    private readonly SessionHarness _harness = new();
    private readonly ShapeObject _left = Boxes.Filled(100, 100, 50, 50);
    private readonly ShapeObject _right = Boxes.Filled(300, 100, 50, 50);
    private readonly ShapeObject _apart = Boxes.Filled(600, 100, 50, 50);

    public GroupCopyAndEraseTests()
    {
        _harness.Session.SetTool(SelectTool.Instance);
        _harness.Session.Board.Reset([_left, _right, _apart], TestBoards.NoAssets);
    }

    private Grouping Grouping => _harness.Session.Board.Grouping;

    private IReadOnlyList<BoardObject> Objects => _harness.Session.Board.Objects;

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void Delete_removes_every_member_and_one_undo_brings_back_the_group()
    {
        var group = GroupOf(_left, _right);

        _harness.Session.KeyDown(new KeyInput(Key.Delete));
        Assert.Equal([_apart], Objects);
        Assert.Empty(Grouping.Groups);

        _harness.Session.Undo();
        Assert.Equal([_left, _right, _apart], Objects);
        Assert.Equal([group], Grouping.Groups);
    }

    [Fact]
    public void Cut_removes_the_whole_group()
    {
        GroupOf(_left, _right);

        _harness.Session.Clipboard.Cut();

        Assert.Equal([_apart], Objects);
        Assert.Empty(Grouping.Groups);
    }

    [Fact]
    public void The_eraser_touching_one_member_erases_the_whole_group()
    {
        GroupOf(_left, _right);
        _harness.Session.SetTool(EraserTool.Instance);

        _harness.Click(120, 120);

        Assert.Equal([_apart], Objects);
        Assert.Empty(Grouping.Groups);
    }

    [Fact]
    public void The_eraser_touching_a_member_of_a_group_inside_another_erases_the_outer_group()
    {
        GroupOf(_left, _right);
        Pick(_left, _apart);
        _harness.Session.Commands.Group();
        _harness.Session.SetTool(EraserTool.Instance);

        _harness.Click(320, 120);

        Assert.Empty(Objects);
    }

    [Fact]
    public void Duplicate_makes_a_new_group_of_new_members_and_selects_it()
    {
        var group = GroupOf(_left, _right);

        _harness.Session.Commands.Duplicate();

        var copy = Assert.Single(Grouping.Groups, candidate => candidate.Id != group.Id);
        Assert.Equal(Objects.Skip(3).Select(boardObject => boardObject.Id), copy.MemberIds);
        Assert.Equal([new Bounds(124, 124, 50, 50), new Bounds(324, 124, 50, 50)], Objects.Skip(3).Select(boardObject => boardObject.Bounds));
        Assert.Equal([copy.Id], _harness.Session.Selection);
        Assert.Equal([group], Grouping.Groups.Take(1));
    }

    [Fact]
    public void Each_paste_makes_another_new_group()
    {
        GroupOf(_left, _right);
        _harness.Session.Clipboard.Copy();

        Paste();
        Paste();

        Assert.Equal(3, Grouping.Groups.Count);
        Assert.Equal(7, Objects.Count);
        Assert.Equal(6, Grouping.Groups.SelectMany(group => group.MemberIds).Distinct().Count());
        Assert.Equal([Grouping.Groups[^1].Id], _harness.Session.Selection);
    }

    [Fact]
    public void Ctrl_drag_copies_a_group_as_a_new_group()
    {
        var group = GroupOf(_left, _right);

        _harness.Drag((120, 120), (120, 320), Modifiers.Control);

        var copy = Assert.Single(Grouping.Groups, candidate => candidate.Id != group.Id);
        Assert.Equal(Objects.Skip(3).Select(boardObject => boardObject.Id), copy.MemberIds);
        Assert.Equal([copy.Id], _harness.Session.Selection);
    }

    [Fact]
    public void Copying_a_group_inside_another_copies_both_levels()
    {
        GroupOf(_left, _right);
        Pick(_left, _apart);
        _harness.Session.Commands.Group();

        _harness.Session.Commands.Duplicate();

        Assert.Equal(4, Grouping.Groups.Count);
        var outerCopy = Grouping.Groups[^1];
        var innerCopy = Grouping.Groups[^2];
        Assert.Contains(innerCopy.Id, outerCopy.MemberIds);
        Assert.Equal(outerCopy.Id, Grouping.OutermostOf(Objects[^1].Id));
        Assert.Equal([outerCopy.Id], _harness.Session.Selection);
    }

    [Fact]
    public void Duplicating_a_group_and_a_loose_object_keeps_the_copied_object_loose()
    {
        GroupOf(_left, _right);
        _harness.Click(620, 120, Modifiers.Control);

        _harness.Session.Commands.Duplicate();

        Assert.Equal(2, Grouping.Groups.Count);
        Assert.Equal(Objects[^1].Id, Grouping.OutermostOf(Objects[^1].Id));
        Assert.Equal([Grouping.Groups[^1].Id, Objects[^1].Id], _harness.Session.Selection);
    }

    [Fact]
    public void A_double_click_on_a_text_inside_a_group_edits_its_words_and_the_group_stays()
    {
        var text = Specimens.Make("text");
        _harness.Session.Board.Reset([text, _apart], TestBoards.NoAssets);
        Pick(text, _apart);
        _harness.Session.Commands.Group();
        var (across, down) = _harness.Session.Viewport.ToScreen(text.Bounds.Middle);

        _harness.Session.DoubleClicked((across, down));
        _harness.Session.TextEdit.Type("changed");
        _harness.Session.TextEdit.Commit();

        Assert.Equal("changed", Assert.IsType<TextObject>(Objects[0]).Text);
        Assert.Single(Grouping.Groups);
    }

    [Fact]
    public void One_undo_after_a_cut_brings_back_the_members_and_the_group()
    {
        var group = GroupOf(_left, _right);
        _harness.Session.Clipboard.Cut();

        _harness.Session.Undo();

        Assert.Equal([_left, _right, _apart], Objects);
        Assert.Equal([group], Grouping.Groups);
    }

    [Fact]
    public void One_undo_after_duplicating_a_group_takes_away_the_copies_and_their_group()
    {
        var group = GroupOf(_left, _right);
        _harness.Session.Commands.Duplicate();

        _harness.Session.Undo();

        Assert.Equal([_left, _right, _apart], Objects);
        Assert.Equal([group], Grouping.Groups);
    }

    [Fact]
    public void Emptying_a_text_in_a_group_of_two_removes_it_and_leaves_the_other_member_loose()
    {
        var text = Specimens.Make("text");
        _harness.Session.Board.Reset([text, _apart], TestBoards.NoAssets);
        Pick(text, _apart);
        _harness.Session.Commands.Group();

        _harness.Session.DoubleClicked(_harness.Session.Viewport.ToScreen(text.Bounds.Middle));
        _harness.Session.TextEdit.Type(string.Empty);
        _harness.Session.TextEdit.Commit();

        Assert.Equal([_apart], Objects);
        Assert.Empty(Grouping.Groups);
    }

    [Fact]
    public void A_paste_refused_on_a_full_board_adds_neither_objects_nor_groups()
    {
        _harness.Session.Board.Reset([.. TestBoards.Dots(BoardLimits.MaxObjects - 3), _left, _right, _apart], TestBoards.NoAssets);
        var group = GroupOf(_left, _right);
        _harness.Session.Clipboard.Copy();

        Paste();

        Assert.Equal(BoardLimits.MaxObjects, Objects.Count);
        Assert.Equal([group], Grouping.Groups);
    }

    private void Paste() => Assert.True(_harness.Session.Clipboard.PasteAsync().IsCompletedSuccessfully);

    private Group GroupOf(params BoardObject[] boardObjects)
    {
        Pick(boardObjects);
        _harness.Session.Commands.Group();
        return Grouping.Groups[^1];
    }

    private void Pick(params BoardObject[] boardObjects)
    {
        _harness.Session.Commands.ClearSelection();
        foreach (var boardObject in boardObjects)
        {
            _harness.Click(boardObject.Bounds.Middle.X, boardObject.Bounds.Middle.Y, Modifiers.Control);
        }
    }
}
