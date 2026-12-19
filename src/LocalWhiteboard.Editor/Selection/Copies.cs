using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;

namespace LocalWhiteboard.Editor.Selection;

/// <summary>Objects being copied, with the groups wholly among them, so a copied group lands as a new group.</summary>
/// <param name="Objects">The objects, in stacking order.</param>
/// <param name="Groups">The groups joining them, in the order they were made.</param>
internal sealed record Copies(IReadOnlyList<BoardObject> Objects, IReadOnlyList<Group> Groups)
{
    /// <summary>The objects and every group wholly among them.</summary>
    /// <param name="objects">The objects, in stacking order.</param>
    /// <param name="grouping">The board's groups.</param>
    /// <returns>What a copy of them holds.</returns>
    public static Copies Of(IReadOnlyList<BoardObject> objects, Grouping grouping) =>
        new(objects, grouping.Within(objects.Select(boardObject => boardObject.Id).ToHashSet()));

    /// <summary>
    /// New copies, moved, every object and group with a new id, each group holding the new members, and each line attached
    /// to the copies of the objects it was attached to; an end whose object is not among these is free.
    /// </summary>
    /// <param name="move">How the copies are moved.</param>
    /// <returns>The new copies.</returns>
    public Copies Renewed(Affine move)
    {
        var newIds = Objects.Select(boardObject => boardObject.Id).Concat(Groups.Select(group => group.Id)).ToDictionary(id => id, _ => Guid.NewGuid());
        return new(
            [.. Objects.Select(boardObject => Copy(boardObject, move, newIds))],
            [.. Groups.Select(group => new Group(newIds[group.Id], [.. group.MemberIds.Select(memberId => newIds[memberId])]))]);
    }

    /// <summary>New copies where they are, every object and group with a new id.</summary>
    /// <returns>The new copies.</returns>
    public Copies WithNewIds() => Renewed(Affine.Translate(0f, 0f));

    /// <summary>The same copies, moved, keeping their ids.</summary>
    /// <param name="move">How they are moved.</param>
    /// <returns>The moved copies.</returns>
    public Copies Moved(Affine move) => this with { Objects = [.. Objects.Select(boardObject => boardObject.Transformed(move))] };

    private static BoardObject Copy(BoardObject original, Affine move, Dictionary<Guid, Guid> newIds)
    {
        var copy = original.Transformed(move, newIds[original.Id]);
        return original is LinkObject link ? ((LinkObject)copy).WithAttachments(link.Attachments.AmongCopies(newIds)) : copy;
    }
}
