using LocalWhiteboard.Domain.Objects.Styles;

namespace LocalWhiteboard.Domain.Objects;

/// <summary>
/// A line, arrow, multi-line or multi-arrow: it joins two ends, each of which may be attached to an object's anchor.
/// A copy with a new id has both ends free.
/// </summary>
public abstract class LinkObject : SpanObject
{
    /// <summary>Initializes a new instance of the <see cref="LinkObject"/> class.</summary>
    /// <param name="kind">The kind of line or arrow.</param>
    /// <param name="corners">Its two ends.</param>
    /// <param name="appearance">How it looks.</param>
    /// <param name="id">The id to keep, or null for a new one.</param>
    /// <param name="angle">How far it is rotated about the middle of its frame.</param>
    private protected LinkObject(ShapeKind kind, ShapeCorners corners, ShapeAppearance appearance, Guid? id, float angle)
        : base(kind, corners, appearance, id, angle)
    {
    }

    /// <summary>Gets what the two ends are attached to; both are free unless said otherwise.</summary>
    public EndAttachments Attachments { get; init; }

    /// <summary>Gets a value indicating whether either end is attached.</summary>
    public bool IsAttached => Attachments != default;

    /// <summary>Gets a value indicating whether both ends are attached.</summary>
    public bool IsAttachedAtBothEnds => From is not null && To is not null;

    /// <summary>Gets what the first end is attached to, or null when it is free.</summary>
    public Attachment? From => Attachments.From;

    /// <summary>Gets what the second end is attached to, or null when it is free.</summary>
    public Attachment? To => Attachments.To;

    /// <summary>Gets nothing: nothing attaches to a line or arrow.</summary>
    public override IReadOnlyList<Anchor> Anchors => [];

    /// <summary>Whether the kind is a line, arrow, multi-line or multi-arrow.</summary>
    /// <param name="kind">The kind of shape.</param>
    /// <returns>True when a shape of this kind joins two ends.</returns>
    public static bool IsLinkKind(ShapeKind kind) => LineObject.IsLineKind(kind) || MultiLineObject.IsMultiLineKind(kind);

    /// <summary>Where one of the two ends appears on the board.</summary>
    /// <param name="which">The end.</param>
    /// <returns>The point.</returns>
    public abstract (float X, float Y) PositionOf(LineEnd which);

    /// <summary>A copy with one end moved; the other stays where it appears on the board. Both stay attached as they were.</summary>
    /// <param name="which">The end to move.</param>
    /// <param name="position">Where it goes, on the board.</param>
    /// <returns>The copy.</returns>
    public abstract LinkObject WithEnd(LineEnd which, (float X, float Y) position);

    /// <summary>A copy attached another way, its ends where they are.</summary>
    /// <param name="attachments">What its ends are attached to.</param>
    /// <returns>The copy.</returns>
    public abstract LinkObject WithAttachments(EndAttachments attachments);

    /// <summary>A copy with one end detached, where it is.</summary>
    /// <param name="which">The end.</param>
    /// <returns>The copy, or this object when that end is free.</returns>
    public LinkObject Detached(LineEnd which) =>
        Attachments.At(which) is null ? this : WithAttachments(Attachments.With(which, null));
}
