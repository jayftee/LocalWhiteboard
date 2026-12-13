using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Rendering.Drawing;
using Microsoft.Graphics.Canvas;
using Windows.UI;

namespace LocalWhiteboard.Rendering.Objects;

/// <summary>Draws lines, arrows, multi-lines and multi-arrows.</summary>
internal static class LinePainter
{
    private const float ArrowHeadSpread = 0.45f;

    /// <summary>Draws a line or arrow in its own frame.</summary>
    /// <param name="session">The session to draw with.</param>
    /// <param name="line">The line or arrow.</param>
    /// <param name="settings">The frame's settings.</param>
    public static void Draw(CanvasDrawingSession session, LineObject line, DrawSettings settings)
    {
        var color = Ink.ToColor(settings.Shown(line.Color));
        session.DrawLine(line.X1, line.Y1, line.X2, line.Y2, color, line.Width, LineStyles.Round);
        if (line.Kind == ShapeKind.Arrow)
        {
            var direction = MathF.Atan2(line.Y2 - line.Y1, line.X2 - line.X1);
            DrawArrowHead(session, new Head((line.X2, line.Y2), direction, line.ArrowHeadLength), color, line.Width);
        }
    }

    /// <summary>Draws a multi-line or multi-arrow, whose nodes are positions on the board.</summary>
    /// <param name="session">The session to draw with.</param>
    /// <param name="multiLine">The multi-line or multi-arrow.</param>
    /// <param name="settings">The frame's settings.</param>
    public static void Draw(CanvasDrawingSession session, MultiLineObject multiLine, DrawSettings settings)
    {
        var color = Ink.ToColor(settings.Shown(multiLine.Color));
        var nodes = multiLine.Nodes;
        for (var index = 1; index < nodes.Count; index++)
        {
            var (from, to) = (nodes[index - 1], nodes[index]);
            session.DrawLine(from.X, from.Y, to.X, to.Y, color, multiLine.Width, LineStyles.Round);
        }

        if (multiLine.HeadDirection is { } direction)
        {
            DrawArrowHead(session, new Head(nodes[^1], direction, multiLine.ArrowHeadLength), color, multiLine.Width);
        }
    }

    private static void DrawArrowHead(CanvasDrawingSession session, Head head, Color color, float width)
    {
        var (tip, direction, length) = head;
        foreach (var side in (ReadOnlySpan<float>)[-ArrowHeadSpread, ArrowHeadSpread])
        {
            var backX = tip.X - (length * MathF.Cos(direction + side));
            var backY = tip.Y - (length * MathF.Sin(direction + side));
            session.DrawLine(tip.X, tip.Y, backX, backY, color, width, LineStyles.Round);
        }
    }

    private readonly record struct Head((float X, float Y) Tip, float Direction, float Length);
}
