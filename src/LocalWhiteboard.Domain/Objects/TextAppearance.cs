using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Objects.Styles;

namespace LocalWhiteboard.Domain.Objects;

/// <summary>How a text looks.</summary>
/// <param name="Color">Its colour.</param>
/// <param name="Size">Its font size.</param>
/// <param name="Style">How it is set.</param>
public readonly record struct TextAppearance(Rgb Color, float Size, TextStyle Style = default);
