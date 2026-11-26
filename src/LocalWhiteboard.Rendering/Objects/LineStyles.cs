using LocalWhiteboard.Domain.Objects.Styles;
using Microsoft.Graphics.Canvas.Geometry;

namespace LocalWhiteboard.Rendering.Objects;

/// <summary>How line ends and joins are drawn: round for everything but the highlighter, whose ends are flat.</summary>
internal static class LineStyles
{
    /// <summary>Gets round ends and joins.</summary>
    public static CanvasStrokeStyle Round { get; } = new() { StartCap = CanvasCapStyle.Round, EndCap = CanvasCapStyle.Round, LineJoin = CanvasLineJoin.Round };

    /// <summary>Gets flat ends with round joins.</summary>
    public static CanvasStrokeStyle Flat { get; } = new() { StartCap = CanvasCapStyle.Flat, EndCap = CanvasCapStyle.Flat, LineJoin = CanvasLineJoin.Round };

    /// <summary>The line style of an ink tool.</summary>
    /// <param name="tool">The tool.</param>
    /// <returns>Flat for the highlighter, round for the others.</returns>
    public static CanvasStrokeStyle For(StrokeTool tool) => tool == StrokeTool.Highlighter ? Flat : Round;
}
