using System.Diagnostics;
using System.Numerics;
using LocalWhiteboard.Editor.Viewing;
using LocalWhiteboard.Rendering.Drawing;
using LocalWhiteboard.Rendering.Objects;
using Microsoft.Graphics.Canvas;

namespace LocalWhiteboard.Rendering.Scenes;

/// <summary>
/// Draws one frame of the canvas from a scene, in this order: the background pattern, the shade beyond the workspace edge, the
/// objects in view, the object being made, the ruler, the selection and its handles, the anchors, the lasso, the marquee, and
/// the eraser ring on top.
/// </summary>
public sealed class SceneRenderer : IDisposable
{
    private readonly BoardRenderer _objects;
    private readonly Action<FrameTiming>? _recordFrame;
    private readonly RulerRenderer _ruler = new();
    private readonly OverlayRenderer _overlays = new();

    /// <summary>Initializes a new instance of the <see cref="SceneRenderer"/> class.</summary>
    /// <param name="objects">What draws the objects; the canvas resets its caches when it recreates its resources.</param>
    /// <param name="recordFrame">Takes each frame's timing while diagnostics are on; null when they are off, so nothing is timed.</param>
    public SceneRenderer(BoardRenderer objects, Action<FrameTiming>? recordFrame = null)
    {
        ArgumentNullException.ThrowIfNull(objects);
        _objects = objects;
        _recordFrame = recordFrame;
    }

    /// <summary>Draws one frame.</summary>
    /// <param name="session">The canvas's session, drawing in screen pixels.</param>
    /// <param name="scene">What to draw.</param>
    public void Draw(CanvasDrawingSession session, Scene scene)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(scene);
        if (_recordFrame is null)
        {
            DrawFrame(session, scene);
            return;
        }

        var started = Stopwatch.GetTimestamp();
        DrawFrame(session, scene);
        _recordFrame(new FrameTiming(Stopwatch.GetElapsedTime(started).TotalMilliseconds, scene.Objects.Count, scene.ShownCount, scene.View.Scale));
    }

    /// <summary>Lets go of the ruler's text format and the dashed line style.</summary>
    public void Dispose()
    {
        _ruler.Dispose();
        _overlays.Dispose();
    }

    private static void DrawAnchors(CanvasDrawingSession session, Scene scene, float zoom)
    {
        if (scene.Anchors is { } anchors)
        {
            OverlayRenderer.DrawAnchors(session, anchors, zoom);
        }
    }

    private void DrawFrame(CanvasDrawingSession session, Scene scene)
    {
        var zoom = scene.View.Scale;
        session.Clear(scene.Look.Dark ? BoardColors.Dark : BoardColors.Light);
        session.Transform = Matrix3x2.CreateScale(zoom) * Matrix3x2.CreateTranslation(scene.View.PanX, scene.View.PanY);
        BackgroundRenderer.DrawPattern(session, scene.Look, scene.VisibleArea, zoom);
        BackgroundRenderer.DrawWorkspaceEdge(session, scene.Look, scene.VisibleArea, zoom);
        DrawObjects(session, scene);
        DrawOverlays(session, scene);
        session.Transform = Matrix3x2.Identity;
        if (scene.EraserRing is { } ring)
        {
            OverlayRenderer.DrawEraserRing(session, ring);
        }
    }

    private void DrawObjects(CanvasDrawingSession session, Scene scene)
    {
        _objects.DarkBoard = scene.Look.Dark;
        foreach (var boardObject in scene.Objects)
        {
            _objects.Draw(session, boardObject, scene.View.Scale, scene.Detail);
        }

        if (scene.LiveObject is { } live)
        {
            _objects.Draw(session, live);
        }
    }

    private void DrawOverlays(CanvasDrawingSession session, Scene scene)
    {
        var zoom = scene.View.Scale;
        if (scene.Ruler is { } ruler)
        {
            _ruler.Draw(session, ruler, scene.Look, zoom);
        }

        _overlays.DrawSelection(session, scene);
        DrawAnchors(session, scene, zoom);
        DrawDraggedOut(session, scene, zoom);
    }

    private void DrawDraggedOut(CanvasDrawingSession session, Scene scene, float zoom)
    {
        if (scene.LassoLoop is { } loop)
        {
            _overlays.DrawLasso(session, loop, zoom);
        }

        if (scene.Marquee is { } marquee)
        {
            OverlayRenderer.DrawMarquee(session, marquee, zoom);
        }
    }
}
