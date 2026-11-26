using System.Numerics;
using System.Runtime.CompilerServices;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Rendering.Drawing;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Geometry;
using Windows.UI;

namespace LocalWhiteboard.Rendering.Objects;

/// <summary>Draws shapes, filled at 22% opacity when they are filled. Triangle and diamond polygons are cached by shape.</summary>
internal sealed class ShapePainter
{
    private const float FillAlpha = 0.22f;
    private const float ArrowHeadSpread = 0.45f;

    private ConditionalWeakTable<ShapeObject, CanvasGeometry> _polygons = [];

    /// <summary>Forgets the cache, whose resources belong to a lost device.</summary>
    public void Reset() => _polygons = [];

    /// <summary>Draws a shape in its own frame.</summary>
    /// <param name="session">The session to draw with.</param>
    /// <param name="shape">The shape.</param>
    /// <param name="settings">The frame's settings.</param>
    public void Draw(CanvasDrawingSession session, ShapeObject shape, DrawSettings settings)
    {
        var ink = settings.Shown(shape.Color);
        var colors = new ShapeColors(Ink.ToColor(ink), Ink.ToColor(ink, FillAlpha));
        if (shape.IsLinear)
        {
            DrawLinear(session, shape, colors.Line);
            return;
        }

        DrawArea(session, shape, colors);
    }

    private static void DrawLinear(CanvasDrawingSession session, ShapeObject shape, Color color)
    {
        session.DrawLine(shape.X1, shape.Y1, shape.X2, shape.Y2, color, shape.Width, LineStyles.Round);
        if (shape.Kind == ShapeKind.Arrow)
        {
            DrawArrowHead(session, shape, color);
        }
    }

    private static void DrawArrowHead(CanvasDrawingSession session, ShapeObject shape, Color color)
    {
        var direction = MathF.Atan2(shape.Y2 - shape.Y1, shape.X2 - shape.X1);
        var length = shape.ArrowHeadLength;
        foreach (var side in (ReadOnlySpan<float>)[-ArrowHeadSpread, ArrowHeadSpread])
        {
            var backX = shape.X2 - (length * MathF.Cos(direction + side));
            var backY = shape.Y2 - (length * MathF.Sin(direction + side));
            session.DrawLine(shape.X2, shape.Y2, backX, backY, color, shape.Width, LineStyles.Round);
        }
    }

    private static void DrawEllipse(CanvasDrawingSession session, ShapeObject shape, ShapeColors colors)
    {
        var frame = shape.Frame;
        var (middleX, middleY) = frame.Middle;
        if (shape.Fill)
        {
            session.FillEllipse(middleX, middleY, frame.Width / 2, frame.Height / 2, colors.Fill);
        }

        session.DrawEllipse(middleX, middleY, frame.Width / 2, frame.Height / 2, colors.Line, shape.Width, LineStyles.Round);
    }

    private static void DrawRectangle(CanvasDrawingSession session, ShapeObject shape, ShapeColors colors)
    {
        var frame = shape.Frame;
        if (shape.Fill)
        {
            session.FillRectangle(frame.X, frame.Y, frame.Width, frame.Height, colors.Fill);
        }

        session.DrawRectangle(frame.X, frame.Y, frame.Width, frame.Height, colors.Line, shape.Width, LineStyles.Round);
    }

    private void DrawArea(CanvasDrawingSession session, ShapeObject shape, ShapeColors colors)
    {
        switch (shape.Kind)
        {
            case ShapeKind.Ellipse:
                DrawEllipse(session, shape, colors);
                break;
            case ShapeKind.Rectangle:
                DrawRectangle(session, shape, colors);
                break;
            default:
                DrawPolygon(session, shape, colors);
                break;
        }
    }

    private void DrawPolygon(CanvasDrawingSession session, ShapeObject shape, ShapeColors colors)
    {
        var polygon = _polygons.GetValue(shape, key => CanvasGeometry.CreatePolygon(session, [.. key.Vertices().Select(vertex => new Vector2(vertex.X, vertex.Y))]));
        if (shape.Fill)
        {
            session.FillGeometry(polygon, colors.Fill);
        }

        session.DrawGeometry(polygon, colors.Line, shape.Width, LineStyles.Round);
    }

    private readonly record struct ShapeColors(Color Line, Color Fill);
}
