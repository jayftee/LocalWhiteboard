using LocalWhiteboard.Domain.Objects.Styles;
using Microsoft.Graphics.Canvas.Text;

namespace LocalWhiteboard.Rendering.Text;

/// <summary>Words to lay out, and how they are set.</summary>
/// <param name="Text">The words.</param>
/// <param name="FontSize">The font size.</param>
/// <param name="Style">Bold, italic, underline and alignment.</param>
/// <param name="Wrapping">Whether lines wrap at the layout's width.</param>
public readonly record struct TextLayoutRequest(string Text, float FontSize, TextStyle Style, CanvasWordWrapping Wrapping);
