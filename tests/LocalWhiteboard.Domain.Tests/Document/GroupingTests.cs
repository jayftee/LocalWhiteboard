using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;

namespace LocalWhiteboard.Domain.Tests.Document;

/// <summary>
/// Groups on the board: kept with the objects in every snapshot, so undo and redo bring them back; at least two members,
/// each a member of one group at most, and never a group inside itself.
/// </summary>
public sealed class GroupingTests
{
    private readonly StrokeObject _first = TestBoards.Dot(1);
    private readonly StrokeObject _second = TestBoards.Dot(2);
    private readonly StrokeObject _third = TestBoards.Dot(3);
    private readonly Board _board = new();

    public GroupingTests() => _board.Reset([_first, _second, _third], TestBoards.NoAssets);

    [Fact]
    public void A_new_board_has_no_groups()
    {
        Assert.Empty(_board.Grouping.Groups);
    }

    [Fact]
    public void Grouping_is_one_undo_step_and_redo_brings_the_group_back()
    {
        var group = new Group(Guid.NewGuid(), [_first.Id, _second.Id]);

        _board.Commit(_board.Objects, _board.Grouping.With(group));
        Assert.Equal([group], _board.Grouping.Groups);

        _board.Undo();
        Assert.Empty(_board.Grouping.Groups);
        _board.Redo();
        Assert.Equal([group], _board.Grouping.Groups);
    }

    [Fact]
    public void An_object_belongs_to_its_outermost_group_and_an_object_in_none_to_itself()
    {
        var inner = new Group(Guid.NewGuid(), [_first.Id, _second.Id]);
        var outer = new Group(Guid.NewGuid(), [inner.Id, _third.Id]);

        var grouping = Grouping.None.With(inner).With(outer);

        Assert.Equal(outer.Id, grouping.OutermostOf(_first.Id));
        Assert.Equal(outer.Id, grouping.OutermostOf(inner.Id));
        Assert.Equal(_third.Id, Grouping.None.OutermostOf(_third.Id));
        Assert.Equal(new[] { _first.Id, _second.Id, _third.Id }.Order(), grouping.ObjectIdsIn(outer.Id).Order());
        Assert.Equal([_third.Id], grouping.ObjectIdsIn(_third.Id));
    }

    [Fact]
    public void The_groups_within_some_objects_are_those_whose_objects_are_all_among_them()
    {
        var inner = new Group(Guid.NewGuid(), [_first.Id, _second.Id]);
        var outer = new Group(Guid.NewGuid(), [inner.Id, _third.Id]);
        var grouping = Grouping.None.With(inner).With(outer);

        Assert.Equal([inner], grouping.Within(new HashSet<Guid> { _first.Id, _second.Id }));
        Assert.Equal([inner, outer], grouping.Within(new HashSet<Guid> { _first.Id, _second.Id, _third.Id }));
        Assert.Empty(grouping.Within(new HashSet<Guid> { _first.Id, _third.Id }));
    }

    [Fact]
    public void Ungrouping_takes_away_one_level_and_puts_the_members_in_the_groups_place()
    {
        var inner = new Group(Guid.NewGuid(), [_first.Id, _second.Id]);
        var outer = new Group(Guid.NewGuid(), [inner.Id, _third.Id]);
        var grouping = Grouping.None.With(inner).With(outer);

        var ungrouped = grouping.Ungrouped(outer.Id);

        Assert.Equal([inner], ungrouped.Groups);
        Assert.Equal(inner.Id, ungrouped.OutermostOf(_first.Id));
        Assert.Equal(_third.Id, ungrouped.OutermostOf(_third.Id));
    }

    [Fact]
    public void Ungrouping_a_group_inside_another_puts_its_members_in_the_outer_group()
    {
        var inner = new Group(Guid.NewGuid(), [_first.Id, _second.Id]);
        var outer = new Group(Guid.NewGuid(), [inner.Id, _third.Id]);
        var grouping = Grouping.None.With(inner).With(outer);

        var ungrouped = grouping.Ungrouped(inner.Id);

        Assert.Equal(new[] { _first.Id, _second.Id, _third.Id }.Order(), ungrouped.Groups.Single().MemberIds.Order());
    }

    [Fact]
    public void A_group_with_fewer_than_two_members_is_refused()
    {
        var single = new Group(Guid.NewGuid(), [_first.Id]);

        Assert.Throws<ArgumentException>(() => _board.Commit(_board.Objects, Grouping.None.With(single)));
    }

    [Fact]
    public void A_group_with_a_member_that_is_not_on_the_board_is_refused()
    {
        var group = new Group(Guid.NewGuid(), [_first.Id, Guid.NewGuid()]);

        Assert.Throws<ArgumentException>(() => _board.Commit(_board.Objects, Grouping.None.With(group)));
    }

    [Fact]
    public void An_object_in_two_groups_is_refused()
    {
        var one = new Group(Guid.NewGuid(), [_first.Id, _second.Id]);
        var other = new Group(Guid.NewGuid(), [_second.Id, _third.Id]);

        Assert.Throws<ArgumentException>(() => _board.Commit(_board.Objects, Grouping.None.With(one).With(other)));
    }

    [Fact]
    public void A_group_inside_itself_is_refused()
    {
        var oneId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var one = new Group(oneId, [otherId, _first.Id]);
        var other = new Group(otherId, [oneId, _second.Id]);

        Assert.Throws<ArgumentException>(() => _board.Commit(_board.Objects, Grouping.None.With(one).With(other)));
    }

    [Fact]
    public void Committing_objects_alone_keeps_the_groups_of_the_objects_that_stay()
    {
        var group = new Group(Guid.NewGuid(), [_first.Id, _second.Id]);
        _board.Commit(_board.Objects, Grouping.None.With(group));

        _board.Commit([_first, _second]);

        Assert.Equal([group], _board.Grouping.Groups);
    }

    [Fact]
    public void Removing_every_member_removes_the_group()
    {
        var group = new Group(Guid.NewGuid(), [_first.Id, _second.Id]);
        _board.Commit(_board.Objects, Grouping.None.With(group));

        _board.Commit([_third]);

        Assert.Empty(_board.Grouping.Groups);
    }

    [Fact]
    public void A_group_left_with_one_member_dissolves_and_the_member_takes_its_place()
    {
        var inner = new Group(Guid.NewGuid(), [_first.Id, _second.Id]);
        var outer = new Group(Guid.NewGuid(), [inner.Id, _third.Id]);
        _board.Commit(_board.Objects, Grouping.None.With(inner).With(outer));

        _board.Commit([_first, _third]);

        var left = Assert.Single(_board.Grouping.Groups);
        Assert.Equal(outer.Id, left.Id);
        Assert.Equal(new[] { _first.Id, _third.Id }.Order(), left.MemberIds.Order());
    }
}
