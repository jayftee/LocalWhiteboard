using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Transform;
using LocalWhiteboard.Editor.Viewing;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Geometry;
using Windows.UI;

namespace LocalWhiteboard.Rendering.Scenes;

/// <summary>Draws what is laid over the objects: the selection, its handles, the lasso, the marquee and the eraser ring.</summary>
internal sealed class OverlayRenderer : IDisposable
{
    private const float HandlePixels = 10f;
    private const float RotateHandleShare = 0.6f;
    private const float LassoLinePixels = 1.5f;
    private const float EraserRingPixels = 14f;
    private const float EraserLinePixels = 1.5f;
    private const float ReferenceLinePixels = 3f;
    private const float AnchorPixels = 4f;
    private const float HighlightedAnchorPixels = 7f;
    private static readonly Color _selectionBlue = Color.FromArgb(255, 0x25, 0x63, 0xeb);
    private static readonly Color _white = Color.FromArgb(255, 255, 255, 255);
    private static readonly Color _lassoFill = Color.FromArgb(28, 37, 99, 235);
    private static readonly Color _marqueeFill = Color.FromArgb(30, 37, 99, 235);
    private static readonly Color _eraserRing = Color.FromArgb(200, 70, 70, 70);
    private readonly CanvasStrokeStyle _dashed = new() { DashStyle = CanvasDashStyle.Dash };
    private readonly CanvasStrokeStyle _solid = new();

    /// <summary>Draws the anchors as small rings, and those a start or end is on as larger filled dots.</summary>
    /// <param name="session">The session, transformed from the board to the screen.</param>
    /// <param name="marks">The anchors to show.</param>
    /// <param name="zoom">The view's zoom.</param>
    public static void DrawAnchors(CanvasDrawingSession session, AnchorMarks marks, float zoom)
    {
        foreach (var (across, down) in marks.ShownAnchors)
        {
            session.FillCircle(across, down, AnchorPixels / zoom, _white);
            session.DrawCircle(across, down, AnchorPixels / zoom, _selectionBlue, 1.5f / zoom);
        }

        foreach (var (across, down) in marks.HighlightedAnchors)
        {
            session.FillCircle(across, down, HighlightedAnchorPixels / zoom, _selectionBlue);
        }
    }

    /// <summary>Draws the marquee being dragged out, filled faintly.</summary>
    /// <param name="session">The session, transformed from the board to the screen.</param>
    /// <param name="marquee">The marquee, on the board.</param>
    /// <param name="zoom">The view's zoom.</param>
    public static void DrawMarquee(CanvasDrawingSession session, Bounds marquee, float zoom)
    {
        session.FillRectangle(marquee.X, marquee.Y, marquee.Width, marquee.Height, _marqueeFill);
        session.DrawRectangle(marquee.X, marquee.Y, marquee.Width, marquee.Height, _selectionBlue, 1f / zoom);
    }

    /// <summary>Draws the eraser's ring, the same size on the screen at any zoom.</summary>
    /// <param name="session">The session, drawing in screen pixels.</param>
    /// <param name="middle">Where the pointer is, on the screen.</param>
    public static void DrawEraserRing(CanvasDrawingSession session, (float X, float Y) middle) =>
        session.DrawCircle(middle.X, middle.Y, EraserRingPixels, _eraserRing, EraserLinePixels);

    /// <summary>
    /// Outlines each selected object, dashed, and the reference solid and heavier: a rotated one by its own rotated box. Each
    /// selected group is outlined by its bounds, dashed. Then, when they show, the rotation handle on its stem above a box that can rotate, and a square on each visible resize handle or line end.
    /// </summary>
    /// <param name="session">The session, transformed from the board to the screen.</param>
    /// <param name="scene">The scene, with its selected objects, reference, handles and zoom.</param>
    public void DrawSelection(CanvasDrawingSession session, Scene scene)
    {
        var zoom = scene.View.Scale;
        foreach (var selected in scene.SelectedObjects)
        {
            if (selected == scene.Reference)
            {
                DrawOutline(session, selected, ReferenceLinePixels / zoom, _solid);
            }
            else
            {
                DrawOutline(session, selected, 1f / zoom, _dashed);
            }
        }

        foreach (var groupBounds in scene.SelectedGroupBounds)
        {
            session.DrawRectangle(groupBounds.X, groupBounds.Y, groupBounds.Width, groupBounds.Height, _selectionBlue, 1f / zoom, _dashed);
        }

        if (scene.ReferenceGroupBounds is { } reference)
        {
            session.DrawRectangle(reference.X, reference.Y, reference.Width, reference.Height, _selectionBlue, ReferenceLinePixels / zoom, _solid);
        }

        if (scene.SelectionBox is { } box)
        {
            DrawHandles(session, box, zoom);
        }
    }

    /// <summary>Draws the lasso loop being drawn, closed, filled faintly and dashed.</summary>
    /// <param name="session">The session, transformed from the board to the screen.</param>
    /// <param name="loop">The loop's points, on the board.</param>
    /// <param name="zoom">The view's zoom.</param>
    public void DrawLasso(CanvasDrawingSession session, IReadOnlyList<(float X, float Y)> loop, float zoom)
    {
        if (loop.Count < 2)
        {
            return;
        }

        using var builder = new CanvasPathBuilder(session);
        builder.BeginFigure(loop[0].X, loop[0].Y);
        foreach (var (across, down) in loop.Skip(1))
        {
            builder.AddLine(across, down);
        }

        builder.EndFigure(CanvasFigureLoop.Closed);
        using var path = CanvasGeometry.CreatePath(builder);
        session.FillGeometry(path, _lassoFill);
        session.DrawGeometry(path, _selectionBlue, LassoLinePixels / zoom, _dashed);
    }

    /// <summary>Lets go of the dashed line style.</summary>
    public void Dispose()
    {
        _dashed.Dispose();
        _solid.Dispose();
    }

    private static void DrawHandles(CanvasDrawingSession session, SelectionBox box, float zoom)
    {
        var line = 1f / zoom;
        var size = HandlePixels / zoom;
        if (box.CanRotate)
        {
            DrawRotateHandle(session, box, zoom);
        }

        foreach (var (across, down) in box.HandlePlaces(zoom))
        {
            session.FillRectangle(across - (size / 2), down - (size / 2), size, size, _white);
            session.DrawRectangle(across - (size / 2), down - (size / 2), size, size, _selectionBlue, line);
        }
    }

    private static void DrawRotateHandle(CanvasDrawingSession session, SelectionBox box, float zoom)
    {
        var line = 1f / zoom;
        var radius = HandlePixels / zoom * RotateHandleShare;
        var (stemX, stemY) = box.RotateStemStart;
        var (rotateX, rotateY) = box.RotateHandle(zoom);
        session.DrawLine(stemX, stemY, rotateX, rotateY, _selectionBlue, line);
        session.FillCircle(rotateX, rotateY, radius, _white);
        session.DrawCircle(rotateX, rotateY, radius, _selectionBlue, line);
    }

    private static void DrawOutline(CanvasDrawingSession session, BoardObject selected, float line, CanvasStrokeStyle style)
    {
        if (selected.Outline is { } corners)
        {
            for (var index = 0; index < corners.Count; index++)
            {
                var (fromX, fromY) = corners[index];
                var (toX, toY) = corners[(index + 1) % corners.Count];
                session.DrawLine(fromX, fromY, toX, toY, _selectionBlue, line, style);
            }

            return;
        }

        var bounds = selected.Bounds;
        session.DrawRectangle(bounds.X, bounds.Y, bounds.Width, bounds.Height, _selectionBlue, line, style);
    }
}
