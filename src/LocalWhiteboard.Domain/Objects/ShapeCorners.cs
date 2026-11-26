namespace LocalWhiteboard.Domain.Objects;

/// <summary>The two opposite corners of a shape's frame, in the order they were dragged; for a line or arrow, its two ends.</summary>
/// <param name="X1">The first corner's x.</param>
/// <param name="Y1">The first corner's y.</param>
/// <param name="X2">The second corner's x.</param>
/// <param name="Y2">The second corner's y.</param>
public readonly record struct ShapeCorners(float X1, float Y1, float X2, float Y2);
