using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Objects.Styles;

namespace LocalWhiteboard.Domain.Objects;

/// <summary>How a note looks.</summary>
/// <param name="Color">Its fill colour; the words are always dark.</param>
/// <param name="FontSize">The font size of its words.</param>
/// <param name="Style">How its words are set.</param>
public readonly record struct NoteAppearance(Rgb Color, float FontSize = 18f, TextStyle Style = default);
