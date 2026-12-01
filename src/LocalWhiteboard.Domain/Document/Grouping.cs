using LocalWhiteboard.Domain.Objects;

namespace LocalWhiteboard.Domain.Document;

/// <summary>
/// The groups on a board, which hold no geometry of their own (ADR 0011). A grouping is never changed; each change makes a
/// new one.
/// </summary>
public sealed class Grouping
{
    private const int MinMembers = 2;

    private readonly Dictionary<Guid, Group> _groups;
    private readonly Dictionary<Guid, Guid> _parentIds;
    private readonly List<Guid> _membersInTwoGroups;

    private Grouping(IReadOnlyList<Group> groups)
    {
        Groups = groups;
        _groups = groups.ToDictionary(group => group.Id);
        var membershipsByMember = groups
            .SelectMany(group => group.MemberIds.Select(memberId => (MemberId: memberId, GroupId: group.Id)))
            .GroupBy(membership => membership.MemberId)
            .ToList();
        _parentIds = membershipsByMember.ToDictionary(memberships => memberships.Key, memberships => memberships.First().GroupId);
        _membersInTwoGroups = [.. membershipsByMember.Where(memberships => memberships.Count() > 1).Select(memberships => memberships.Key)];
    }

    /// <summary>Gets a board's grouping when it has no groups.</summary>
    public static Grouping None { get; } = new([]);

    /// <summary>Gets the groups.</summary>
    public IReadOnlyList<Group> Groups { get; }

    /// <summary>Whether an id is a group's.</summary>
    /// <param name="id">An object's or a group's id.</param>
    /// <returns>True for a group's id.</returns>
    public bool IsGroup(Guid id) => _groups.ContainsKey(id);

    /// <summary>The grouping with one more group.</summary>
    /// <param name="group">The new group.</param>
    /// <returns>The new grouping.</returns>
    public Grouping With(Group group) => new([.. Groups, group]);

    /// <summary>The group at the top of an object's or a group's chain of groups, or the id itself when it is in none.</summary>
    /// <param name="id">An object's or a group's id.</param>
    /// <returns>The outermost group's id, or the id itself.</returns>
    public Guid OutermostOf(Guid id)
    {
        for (var step = 0; step <= Groups.Count && _parentIds.TryGetValue(id, out var parentId); step++)
        {
            id = parentId;
        }

        return id;
    }

    /// <summary>The ids of the objects a group holds, in it and in its groups; for an object's id, the object itself.</summary>
    /// <param name="id">An object's or a group's id.</param>
    /// <returns>The objects' ids.</returns>
    public IReadOnlyList<Guid> ObjectIdsIn(Guid id) =>
        _groups.TryGetValue(id, out var group) ? [.. group.MemberIds.SelectMany(ObjectIdsIn)] : [id];

    /// <summary>The groups whose objects are all among these, in the order they were made.</summary>
    /// <param name="objectIds">The ids of the objects.</param>
    /// <returns>The groups.</returns>
    public IReadOnlyList<Group> Within(IReadOnlySet<Guid> objectIds) =>
        [.. Groups.Where(group => ObjectIdsIn(group.Id).All(objectIds.Contains))];

    /// <summary>The members of a group, in stacking order.</summary>
    /// <param name="groupId">The group's id.</param>
    /// <returns>Its members' ids.</returns>
    public IReadOnlyList<Guid> MembersOf(Guid groupId) => _groups[groupId].MemberIds;

    /// <summary>The grouping with one group taken apart: its members take its place, in the group it was in, if any.</summary>
    /// <param name="groupId">The group's id.</param>
    /// <returns>The new grouping.</returns>
    public Grouping Ungrouped(Guid groupId) =>
        _groups.TryGetValue(groupId, out var ungrouped) ? Replaced(ungrouped, ungrouped.MemberIds) : this;

    /// <summary>
    /// The grouping for a board that holds only these objects: members no longer there are dropped, and a group left with one
    /// member dissolves into it, which takes its place.
    /// </summary>
    /// <param name="objectIds">The ids of the objects the board holds.</param>
    /// <returns>The new grouping.</returns>
    public Grouping PrunedTo(IReadOnlySet<Guid> objectIds)
    {
        ArgumentNullException.ThrowIfNull(objectIds);
        var pruned = this;
        while (pruned.FirstUnsound(objectIds) is { } unsound)
        {
            List<Guid> keptIds = [.. unsound.MemberIds.Where(memberId => objectIds.Contains(memberId) || pruned.IsGroup(memberId))];
            pruned = keptIds.Count >= MinMembers
                ? new([.. pruned.Groups.Select(group => group == unsound ? group with { MemberIds = keptIds } : group)])
                : pruned.Replaced(unsound, keptIds);
        }

        return pruned;
    }

    /// <summary>Checks the rules every grouping on a board keeps.</summary>
    /// <param name="objects">The board's objects.</param>
    /// <exception cref="ArgumentException">
    /// A group has fewer than two members, has a member that is not on the board, or is inside itself; or an object or group is
    /// a member of two groups.
    /// </exception>
    internal void Check(IReadOnlyList<BoardObject> objects)
    {
        if (_membersInTwoGroups.Count > 0)
        {
            throw new ArgumentException($"{_membersInTwoGroups[0]} is a member of two groups.", nameof(objects));
        }

        var objectIds = objects.Select(boardObject => boardObject.Id).ToHashSet();
        foreach (var group in Groups)
        {
            if (HasTooFewMembers(group))
            {
                throw new ArgumentException($"Group {group.Id} has fewer than two members.", nameof(objects));
            }

            if (HasMissingMember(group, objectIds))
            {
                throw new ArgumentException($"Group {group.Id} has a member that is not on the board.", nameof(objects));
            }

            if (Holds(group.Id, group.Id, 0))
            {
                throw new ArgumentException($"Group {group.Id} is inside itself.", nameof(objects));
            }
        }
    }

    private static bool HasTooFewMembers(Group group) => group.MemberIds.Count < MinMembers;

    private bool Holds(Guid outerId, Guid id, int depth) =>
        depth <= Groups.Count
        && _groups.TryGetValue(outerId, out var outer)
        && outer.MemberIds.Any(memberId => memberId == id || Holds(memberId, id, depth + 1));

    private Group? FirstUnsound(IReadOnlySet<Guid> objectIds) =>
        Groups.FirstOrDefault(group => HasTooFewMembers(group) || HasMissingMember(group, objectIds));

    private bool HasMissingMember(Group group, IReadOnlySet<Guid> objectIds) =>
        group.MemberIds.Any(memberId => objectIds.Contains(memberId) is false && IsGroup(memberId) is false);

    /// <summary>The grouping without a group, whose place in the group it was in, if any, goes to other members.</summary>
    private Grouping Replaced(Group removed, IReadOnlyList<Guid> replacementIds) =>
        new([.. Groups
            .Where(group => group != removed)
            .Select(group => group.MemberIds.Contains(removed.Id)
                ? group with { MemberIds = [.. group.MemberIds.SelectMany(memberId => memberId == removed.Id ? replacementIds : [memberId])] }
                : group)]);
}
