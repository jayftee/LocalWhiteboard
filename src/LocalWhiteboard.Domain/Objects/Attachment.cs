namespace LocalWhiteboard.Domain.Objects;

/// <summary>What one end of a line or arrow is attached to.</summary>
/// <param name="ObjectId">The object's id.</param>
/// <param name="Side">Which of its anchors.</param>
public readonly record struct Attachment(Guid ObjectId, AnchorSide Side);
