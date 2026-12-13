namespace LocalWhiteboard.Editor.Viewing;

/// <summary>The anchors to draw while the start or end of a line or arrow is near an object.</summary>
/// <param name="ShownAnchors">Every anchor to show, on the board.</param>
/// <param name="HighlightedAnchors">Those a start or end is on now.</param>
public sealed record AnchorMarks(IReadOnlyList<(float X, float Y)> ShownAnchors, IReadOnlyList<(float X, float Y)> HighlightedAnchors);
