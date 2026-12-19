using LocalWhiteboard.Domain.Objects;

namespace LocalWhiteboard.Domain.Snapping;

/// <summary>An anchor an end has snapped to.</summary>
/// <param name="Attachment">What the end attaches to if it is let go here.</param>
/// <param name="Position">Where the anchor is, on the board.</param>
public readonly record struct AnchorHit(Attachment Attachment, (float X, float Y) Position);
