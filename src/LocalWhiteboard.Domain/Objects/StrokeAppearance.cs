using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Objects.Styles;

namespace LocalWhiteboard.Domain.Objects;

/// <summary>How a stroke looks.</summary>
/// <param name="Tool">The ink tool it was drawn with.</param>
/// <param name="Color">Its colour.</param>
/// <param name="Width">Its line width.</param>
/// <param name="PressureSensitive">Whether the line width follows each point's pressure; otherwise it is constant and smoothed.</param>
public readonly record struct StrokeAppearance(StrokeTool Tool, Rgb Color, float Width, bool PressureSensitive);
