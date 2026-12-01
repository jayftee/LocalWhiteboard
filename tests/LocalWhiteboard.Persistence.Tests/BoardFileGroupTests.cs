using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Persistence.Tests.Support;

namespace LocalWhiteboard.Persistence.Tests;

/// <summary>
/// Groups in a board file: a top-level <c>groups</c> array naming each group's members by id, written only when the board
/// has groups. Objects keep their ids when a file is opened, so the groups still find them.
/// </summary>
public sealed class BoardFileGroupTests
{
    private const string FirstId = "11111111-1111-1111-1111-111111111111";
    private const string SecondId = "22222222-2222-2222-2222-222222222222";
    private const string ThirdId = "33333333-3333-3333-3333-333333333333";
    private const string GroupId = "99999999-9999-9999-9999-999999999999";
    private const string OtherGroupId = "88888888-8888-8888-8888-888888888888";

    private readonly StrokeObject _first = TestBoards.Dot(1);
    private readonly StrokeObject _second = TestBoards.Dot(2);
    private readonly StrokeObject _third = TestBoards.Dot(3);

    [Fact]
    public void Objects_keep_the_ids_written_in_the_file()
    {
        var opened = BoardFiles.Open(BoardFiles.Save(_first, _second));

        Assert.Equal([_first.Id, _second.Id], opened.Objects.Select(boardObject => boardObject.Id));
    }

    [Fact]
    public void An_object_with_a_missing_unreadable_or_repeated_id_gets_a_new_one()
    {
        var opened = BoardFiles.Open(Board(Dot(FirstId), Dot(FirstId), Dot("not-an-id"), Dot(null)));

        var ids = opened.Objects.Select(boardObject => boardObject.Id).ToList();
        Assert.Equal(4, ids.Count);
        Assert.Equal(Guid.Parse(FirstId), ids[0]);
        Assert.Equal(4, ids.Distinct().Count());
    }

    [Fact]
    public void Nested_groups_are_saved_and_open_again_the_same()
    {
        var inner = new Group(Guid.NewGuid(), [_first.Id, _second.Id]);
        var outer = new Group(Guid.NewGuid(), [inner.Id, _third.Id]);
        var document = new BoardDocument([_first, _second, _third], TestBoards.NoAssets) { Grouping = Grouping.None.With(inner).With(outer) };

        var opened = BoardFiles.Open(BoardFiles.Save(document));

        Assert.Equal(
            [(inner.Id, inner.MemberIds), (outer.Id, outer.MemberIds)],
            opened.Grouping.Groups.Select(group => (group.Id, group.MemberIds)));
        Assert.Equal(0, opened.SkippedObjects);
    }

    [Fact]
    public void The_groups_are_written_as_ids_after_the_objects()
    {
        var group = new Group(Guid.Parse(GroupId), [_first.Id, _second.Id]);
        var document = new BoardDocument([_first, _second], TestBoards.NoAssets) { Grouping = Grouping.None.With(group) };

        var text = BoardFiles.Save(document).ReplaceLineEndings("\n");

        var expected = $$"""
                "groups": [
                    {
                        "id": "{{GroupId}}",
                        "members": [
                            "{{_first.Id}}",
                            "{{_second.Id}}"
                        ]
                    }
                ],
            """.ReplaceLineEndings("\n");
        Assert.Contains(expected, text, StringComparison.Ordinal);
        Assert.True(text.IndexOf("\"objs\"", StringComparison.Ordinal) < text.IndexOf("\"groups\"", StringComparison.Ordinal));
    }

    [Fact]
    public void A_board_without_groups_has_no_groups_key()
    {
        Assert.DoesNotContain("\"groups\"", BoardFiles.Save(_first, _second), StringComparison.Ordinal);
    }

    [Fact]
    public void A_member_that_is_not_on_the_board_is_dropped()
    {
        var opened = BoardFiles.Open(Board([Dot(FirstId), Dot(SecondId)], Group(GroupId, FirstId, SecondId, ThirdId)));

        Assert.Equal([Guid.Parse(FirstId), Guid.Parse(SecondId)], opened.Grouping.Groups.Single().MemberIds);
        Assert.Equal(0, opened.SkippedObjects);
    }

    [Fact]
    public void A_member_already_in_an_earlier_group_is_dropped_from_the_later_one()
    {
        var opened = BoardFiles.Open(Board([Dot(FirstId), Dot(SecondId), Dot(ThirdId)], Group(GroupId, FirstId, SecondId), Group(OtherGroupId, SecondId, ThirdId)));

        var group = Assert.Single(opened.Grouping.Groups);
        Assert.Equal(Guid.Parse(GroupId), group.Id);
        Assert.Equal(1, opened.SkippedObjects);
    }

    [Fact]
    public void A_group_that_is_dropped_leaves_its_members_free_for_a_later_group()
    {
        var opened = BoardFiles.Open(Board([Dot(FirstId), Dot(SecondId), Dot(ThirdId)], Group(OtherGroupId, FirstId, "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), Group(GroupId, FirstId, SecondId)));

        var group = Assert.Single(opened.Grouping.Groups);
        Assert.Equal(Guid.Parse(GroupId), group.Id);
        Assert.Equal([Guid.Parse(FirstId), Guid.Parse(SecondId)], group.MemberIds);
        Assert.Equal(1, opened.SkippedObjects);
    }

    [Fact]
    public void A_group_left_with_fewer_than_two_members_is_dropped_and_counted()
    {
        var opened = BoardFiles.Open(Board([Dot(FirstId), Dot(SecondId)], Group(GroupId, FirstId, ThirdId)));

        Assert.Empty(opened.Grouping.Groups);
        Assert.Equal(2, opened.Objects.Count);
        Assert.Equal(1, opened.SkippedObjects);
    }

    [Fact]
    public void A_group_inside_itself_is_dropped_and_counted()
    {
        var opened = BoardFiles.Open(Board([Dot(FirstId), Dot(SecondId)], Group(GroupId, OtherGroupId, FirstId), Group(OtherGroupId, GroupId, SecondId)));

        Assert.Empty(opened.Grouping.Groups);
        Assert.Equal(2, opened.SkippedObjects);
    }

    [Fact]
    public void A_damaged_group_entry_is_skipped_and_counted()
    {
        var opened = BoardFiles.Open(Board([Dot(FirstId), Dot(SecondId)], "5", """{"id":"nope","members":[]}""", """{"members":["x"]}""", Group(GroupId, FirstId, SecondId)));

        Assert.Single(opened.Grouping.Groups);
        Assert.Equal(3, opened.SkippedObjects);
    }

    private static string Dot(string? id) =>
        (id is null ? "{" : "{\"id\":\"" + id + "\",") + "\"type\":\"stroke\",\"tool\":\"pen\",\"color\":\"#000\",\"width\":2,\"pts\":[[1,1,0.5]]}";

    private static string Group(string id, params string[] memberIds) =>
        $$"""{"id":"{{id}}","members":[{{string.Join(",", memberIds.Select(memberId => $"\"{memberId}\""))}}]}""";

    private static string Board(params string[] objectJsons) => Board(objectJsons, []);

    private static string Board(string[] objectJsons, params string[] groupJsons) =>
        "{\"format\":\"local-whiteboard\",\"objs\":[" + string.Join(",", objectJsons) + "],\"groups\":[" + string.Join(",", groupJsons) + "]}";
}
