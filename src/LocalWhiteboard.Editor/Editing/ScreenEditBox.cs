using LocalWhiteboard.Domain.Geometry;

namespace LocalWhiteboard.Editor.Editing;

/// <summary>The edit box on the screen, in pixels, for the window to set on its text box.</summary>
/// <param name="Box">Where it is on the canvas before it is rotated, and its size.</param>
/// <param name="FontSize">The font size.</param>
/// <param name="Padding">How far the words are kept from its edges.</param>
public readonly record struct ScreenEditBox(Bounds Box, float FontSize, float Padding);
