using System.Numerics;
using System.Runtime.CompilerServices;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Rendering.Drawing;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Geometry;
using Windows.UI;

namespace LocalWhiteboard.Rendering.Objects;

/// <summary>Draws strokes. Smoothed paths are cached by point array, which every copy of a stroke that keeps its points shares.</summary>
internal sealed class StrokePainter
{
    private ConditionalWeakTable<IReadOnlyList<PenPoint>, CanvasGeometry> _paths = [];

    /// <summary>Forgets the cache, whose resources belong to a lost device.</summary>
    public void Reset() => _paths = [];

    /// <summary>Draws a stroke in its own frame, in as much detail as its size on screen is worth.</summary>
    /// <param name="session">The session to draw with.</param>
    /// <param name="stroke">The stroke.</param>
    /// <param name="settings">The frame's settings.</param>
    public void Draw(CanvasDrawingSession session, StrokeObject stroke, DrawSettings settings)
    {
        var points = stroke.Points;
        if (points.Count == 0)
        {
            return;
        }

        var color = Ink.ToColor(settings.Shown(stroke.Color), stroke.Alpha);
        if (points.Count == 1)
        {
            session.FillCircle(points[0].X, points[0].Y, stroke.Width / 2, color);
            return;
        }

        DrawLine(session, stroke, color, settings);
    }

    private static void DrawDot(CanvasDrawingSession session, StrokeObject stroke, Color color, float zoom)
    {
        var size = DetailLevel.DotSize(stroke.Width, zoom);
        var (middleX, middleY) = stroke.Bounds.Middle;
        session.FillRectangle(middleX - (size / 2), middleY - (size / 2), size, size, color);
    }

    private static void DrawSketch(CanvasDrawingSession session, StrokeObject stroke, Color color, float zoom)
    {
        var thickness = DetailLevel.SketchThickness(stroke.Width, zoom);
        var style = LineStyles.For(stroke.Tool);
        var points = stroke.Points;
        PenPoint first = points[0], middle = points[points.Count / 2], last = points[^1];
        session.DrawLine(first.X, first.Y, middle.X, middle.Y, color, thickness, style);
        session.DrawLine(middle.X, middle.Y, last.X, last.Y, color, thickness, style);
    }

    private static void DrawPressureSegments(CanvasDrawingSession session, StrokeObject stroke, Color color)
    {
        var points = stroke.Points;
        for (var index = 1; index < points.Count; index++)
        {
            PenPoint start = points[index - 1], end = points[index];
            var width = PressureWidth.Of(stroke.Width, (start.Pressure + end.Pressure) / 2);
            session.DrawLine(start.X, start.Y, end.X, end.Y, color, width, LineStyles.Round);
        }
    }

    private static CanvasGeometry SmoothedPath(ICanvasResourceCreator resourceCreator, IReadOnlyList<PenPoint> points)
    {
        using var builder = new CanvasPathBuilder(resourceCreator);
        builder.BeginFigure(points[0].X, points[0].Y);
        for (var index = 1; index < points.Count - 1; index++)
        {
            PenPoint point = points[index], next = points[index + 1];
            builder.AddQuadraticBezier(new Vector2(point.X, point.Y), new Vector2((point.X + next.X) / 2, (point.Y + next.Y) / 2));
        }

        builder.AddLine(points[^1].X, points[^1].Y);
        builder.EndFigure(CanvasFigureLoop.Open);
        return CanvasGeometry.CreatePath(builder);
    }

    private void DrawLine(CanvasDrawingSession session, StrokeObject stroke, Color color, DrawSettings settings)
    {
        switch (DetailLevel.StrokeLookFor(stroke.Bounds, settings.Zoom, settings.Detail))
        {
            case StrokeLook.Dot:
                DrawDot(session, stroke, color, settings.Zoom);
                break;
            case StrokeLook.Sketch:
                DrawSketch(session, stroke, color, settings.Zoom);
                break;
            default:
                DrawFull(session, stroke, color);
                break;
        }
    }

    private void DrawFull(CanvasDrawingSession session, StrokeObject stroke, Color color)
    {
        if (stroke.PressureSensitive)
        {
            DrawPressureSegments(session, stroke, color);
            return;
        }

        var path = _paths.GetValue(stroke.Points, points => SmoothedPath(session, points));
        session.DrawGeometry(path, color, stroke.Width, LineStyles.For(stroke.Tool));
    }
}
