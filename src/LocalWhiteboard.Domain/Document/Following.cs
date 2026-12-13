using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;

namespace LocalWhiteboard.Domain.Document;

/// <summary>
/// Keeps attached ends on their anchors. An end whose object is gone is left where it is, detached. The nodes between the
/// ends stay, unless both ends move by the same offset, which moves the whole path.
/// </summary>
public static class Following
{
    private const float Slack = 0.01f;

    /// <summary>The objects with every attached end put back on its anchor.</summary>
    /// <param name="objects">The board's objects, as a change leaves them.</param>
    /// <returns>The same list when nothing had to change.</returns>
    public static IReadOnlyList<BoardObject> Apply(IReadOnlyList<BoardObject> objects) =>
        Attached(objects, (link, targets) => Follow(Freed(link, targets), targets));

    /// <summary>The objects with every attachment to an object that is not among them dropped, and nothing moved.</summary>
    /// <param name="objects">The objects.</param>
    /// <returns>The same list when nothing had to change.</returns>
    public static IReadOnlyList<BoardObject> WithoutStrays(IReadOnlyList<BoardObject> objects) => Attached(objects, Freed);

    /// <summary>The objects of a move, with each end detached whose object is not moving with its line.</summary>
    /// <param name="movingObjects">The objects being moved.</param>
    /// <returns>The same objects, some of their lines detached.</returns>
    public static IReadOnlyList<BoardObject> DetachedFromTheRest(IReadOnlyList<BoardObject> movingObjects)
    {
        ArgumentNullException.ThrowIfNull(movingObjects);
        var movingIds = movingObjects.Select(boardObject => boardObject.Id).ToHashSet();
        return [.. movingObjects.Select(boardObject => boardObject is LinkObject link ? Keeping(link, movingIds) : boardObject)];
    }

    private static LinkObject Keeping(LinkObject link, HashSet<Guid> objectIds) =>
        DetachedWhere(link, which => link.Attachments.At(which) is { } end && objectIds.Contains(end.ObjectId) == false);

    private static LinkObject DetachedWhere(LinkObject link, Func<LineEnd, bool> isLoose) =>
        Enum.GetValues<LineEnd>().Where(isLoose).Aggregate(link, (detached, which) => detached.Detached(which));

    private static IReadOnlyList<BoardObject> Attached(IReadOnlyList<BoardObject> objects, Func<LinkObject, Targets, LinkObject> change)
    {
        ArgumentNullException.ThrowIfNull(objects);
        if (objects.Any(IsAttached) == false)
        {
            return objects;
        }

        var boardObjects = objects.DistinctBy(boardObject => boardObject.Id).ToDictionary(boardObject => boardObject.Id);
        BoardObject[] changedObjects = [.. objects.Select(boardObject => IsAttached(boardObject)
            ? change((LinkObject)boardObject, TargetsOf((LinkObject)boardObject, boardObjects))
            : boardObject)];
        return changedObjects.SequenceEqual(objects) ? objects : changedObjects;
    }

    private static bool IsAttached(BoardObject boardObject) => boardObject is LinkObject link && link.Attachments != default;

    private static Targets TargetsOf(LinkObject link, Dictionary<Guid, BoardObject> boardObjects) =>
        new(AnchorOf(link.From, boardObjects), AnchorOf(link.To, boardObjects));

    private static (float X, float Y)? AnchorOf(Attachment? attachment, Dictionary<Guid, BoardObject> boardObjects)
    {
        if (attachment is not { } end || boardObjects.TryGetValue(end.ObjectId, out var target) == false)
        {
            return null;
        }

        return target.Anchors.Where(anchor => anchor.Side == end.Side).Select(anchor => ((float X, float Y)?)anchor.Position).FirstOrDefault();
    }

    /// <summary>The line with each end free that has no anchor to be on.</summary>
    private static LinkObject Freed(LinkObject link, Targets targets) =>
        DetachedWhere(link, which => targets.At(which) is null);

    private static LinkObject Follow(LinkObject link, Targets targets)
    {
        var startShift = ShiftTo(link, LineEnd.Start, targets.From);
        var endShift = ShiftTo(link, LineEnd.End, targets.To);
        if (IsNone(startShift) && IsNone(endShift))
        {
            return link;
        }

        if (IsNone((startShift.X - endShift.X, startShift.Y - endShift.Y)))
        {
            var wholePath = (LinkObject)link.Transformed(Affine.Translate(startShift.X, startShift.Y));
            link = Workspace.Contains(wholePath.Bounds) ? wholePath : link;
        }

        return Placed(Placed(link, LineEnd.Start, targets.From), LineEnd.End, targets.To);
    }

    private static (float X, float Y) ShiftTo(LinkObject link, LineEnd which, (float X, float Y)? target)
    {
        if (target is not { } anchor)
        {
            return (0f, 0f);
        }

        var (endX, endY) = link.PositionOf(which);
        return (anchor.X - endX, anchor.Y - endY);
    }

    private static bool IsNone((float X, float Y) shift) => MathF.Abs(shift.X) <= Slack && MathF.Abs(shift.Y) <= Slack;

    private static LinkObject Placed(LinkObject link, LineEnd which, (float X, float Y)? target) =>
        target is { } anchor && link.PositionOf(which) != anchor ? link.WithEnd(which, anchor) : link;

    private readonly record struct Targets((float X, float Y)? From, (float X, float Y)? To)
    {
        public (float X, float Y)? At(LineEnd which) => which == LineEnd.Start ? From : To;
    }
}
