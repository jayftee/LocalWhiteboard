using System.Text.Json;
using LocalWhiteboard.Domain.Document;

namespace LocalWhiteboard.Persistence;

/// <summary>
/// The file's <c>groups</c> array as read, resolved once every object is known. Reading is lenient: a damaged entry is
/// skipped, a member that is not on the board, or already a member of an earlier group, is dropped, and a group left with
/// fewer than two members, or inside itself, is dropped. Each group dropped or skipped is counted.
/// </summary>
internal sealed class GroupEntries
{
    private const int MinMembers = 2;

    private readonly List<Group> _groups = [];
    private int _skippedCount;

    /// <summary>Reads the array, leaving the reader on its end.</summary>
    /// <param name="reader">The reader, on the array's start.</param>
    public void Read(ref Utf8JsonReader reader)
    {
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            if (reader.TokenType == JsonTokenType.StartObject && ReadGroup(ref reader) is { } group)
            {
                _groups.Add(group);
            }
            else
            {
                reader.Skip();
                _skippedCount++;
            }
        }
    }

    /// <summary>The groups that hold up on a board with these objects.</summary>
    /// <param name="objectIds">The ids of the board's objects.</param>
    /// <param name="skippedCount">How many groups were damaged or dropped.</param>
    /// <returns>The board's groups.</returns>
    public Grouping Resolve(IReadOnlySet<Guid> objectIds, out int skippedCount)
    {
        List<Group> distinctGroups = [.. _groups.DistinctBy(group => group.Id).Where(group => objectIds.Contains(group.Id) is false)];
        var knownIds = objectIds.Concat(distinctGroups.Select(group => group.Id)).ToHashSet();
        var claimedIds = new HashSet<Guid>();
        List<Group> claimedGroups = [];
        foreach (var group in distinctGroups)
        {
            List<Guid> freeIds = [.. group.MemberIds.Distinct().Where(memberId => memberId != group.Id && knownIds.Contains(memberId) && claimedIds.Contains(memberId) is false)];
            if (freeIds.Count >= MinMembers)
            {
                claimedIds.UnionWith(freeIds);
                claimedGroups.Add(group with { MemberIds = freeIds });
            }
        }

        var resolved = claimedGroups
            .Where(group => InsideItself(group.Id, claimedGroups) is false)
            .Aggregate(Grouping.None, (grouping, group) => grouping.With(group))
            .PrunedTo(objectIds);
        skippedCount = _skippedCount + _groups.Count - resolved.Groups.Count;
        return resolved;
    }

    private static Group? ReadGroup(ref Utf8JsonReader reader)
    {
        Guid? id = null;
        List<Guid> memberIds = [];
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            var key = reader.GetString();
            reader.Read();
            if (key == "id" && reader.TokenType == JsonTokenType.String && Guid.TryParse(reader.GetString(), out var groupId))
            {
                id = groupId;
            }
            else if (key == "members" && reader.TokenType == JsonTokenType.StartArray)
            {
                ReadMemberIds(ref reader, memberIds);
            }
            else
            {
                reader.Skip();
            }
        }

        return id is { } readId ? new Group(readId, memberIds) : null;
    }

    private static void ReadMemberIds(ref Utf8JsonReader reader, List<Guid> memberIds)
    {
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            if (reader.TokenType == JsonTokenType.String && Guid.TryParse(reader.GetString(), out var memberId))
            {
                memberIds.Add(memberId);
            }
            else
            {
                reader.Skip();
            }
        }
    }

    /// <summary>Whether a group holds itself, directly or through the groups it holds.</summary>
    private static bool InsideItself(Guid groupId, IReadOnlyList<Group> groups)
    {
        var membersById = groups.ToDictionary(group => group.Id, group => group.MemberIds);
        var visitedIds = new HashSet<Guid>();
        var pendingIds = new Stack<Guid>(membersById[groupId]);
        while (pendingIds.TryPop(out var id))
        {
            if (id == groupId)
            {
                return true;
            }

            if (visitedIds.Add(id) && membersById.TryGetValue(id, out var memberIds))
            {
                foreach (var memberId in memberIds)
                {
                    pendingIds.Push(memberId);
                }
            }
        }

        return false;
    }
}
