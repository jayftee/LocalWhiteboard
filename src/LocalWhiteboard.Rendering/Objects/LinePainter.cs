using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Rendering.Drawing;
using Microsoft.Graphics.Canvas;
using Windows.UI;

namespace LocalWhiteboard.Rendering.Objects;

/// <summary>Draws lines and arrows.</summary>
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
            DrawArrowHead(session, line, color);
        }
    }

    private static void DrawArrowHead(CanvasDrawingSession session, LineObject line, Color color)
    {
        var direction = MathF.Atan2(line.Y2 - line.Y1, line.X2 - line.X1);
        var length = line.ArrowHeadLength;
        foreach (var side in (ReadOnlySpan<float>)[-ArrowHeadSpread, ArrowHeadSpread])
        {
            var backX = line.X2 - (length * MathF.Cos(direction + side));
            var backY = line.Y2 - (length * MathF.Sin(direction + side));
            session.DrawLine(line.X2, line.Y2, backX, backY, color, line.Width, LineStyles.Round);
        }
    }
}
