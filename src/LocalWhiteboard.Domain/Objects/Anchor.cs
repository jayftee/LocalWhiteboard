namespace LocalWhiteboard.Domain.Objects;

/// <summary>A spot on an object that the start or end of a line or arrow attaches to.</summary>
/// <param name="Side">Which of the object's anchors it is.</param>
/// <param name="Position">Where it is on the board, turned with the object.</param>
public readonly record struct Anchor(AnchorSide Side, (float X, float Y) Position);
