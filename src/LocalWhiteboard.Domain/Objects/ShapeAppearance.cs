using LocalWhiteboard.Domain.Color;

namespace LocalWhiteboard.Domain.Objects;

/// <summary>How a shape looks.</summary>
/// <param name="Color">Its colour.</param>
/// <param name="Width">Its line width.</param>
/// <param name="Fill">Whether its inside is filled.</param>
public readonly record struct ShapeAppearance(Rgb Color, float Width, bool Fill);
