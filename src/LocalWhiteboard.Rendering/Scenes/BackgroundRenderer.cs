using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Snapping;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Persistence;
using Microsoft.Graphics.Canvas;
using Windows.UI;

namespace LocalWhiteboard.Rendering.Scenes;

/// <summary>Draws what lies under the objects: the background pattern, and the shade beyond the workspace edge.</summary>
internal static class BackgroundRenderer
{
    private const float Extent = BoardLimits.WorkspaceExtent;
    private const float FewestPixelsApart = 14f;
    private const float DotRadiusPixels = 1.3f;
    private const float EdgePixels = 2f;
    private static readonly Color _patternOnLight = Color.FromArgb(51, 0, 0, 0);
    private static readonly Color _patternOnDark = Color.FromArgb(51, 255, 255, 255);
    private static readonly Color _shadeOnLight = Color.FromArgb(48, 0, 0, 0);
    private static readonly Color _shadeOnDark = Color.FromArgb(90, 0, 0, 0);
    private static readonly Color _edge = Color.FromArgb(200, 120, 120, 130);

    private static readonly Dictionary<string, Action<CanvasDrawingSession, Grid>> _patterns = new(StringComparer.Ordinal)
    {
        [Backgrounds.Dots] = DrawDots,
        [Backgrounds.Grid] = (session, grid) =>
        {
            DrawDownLines(session, grid);
            DrawAcrossLines(session, grid);
        },
        [Backgrounds.Lines] = DrawAcrossLines,
    };

    /// <summary>
    /// Draws the pattern at every grid step, the spacing snap to grid uses. Zoomed far out, the step doubles until the pattern
    /// is at least 14 screen pixels apart.
    /// </summary>
    /// <param name="session">The session, transformed from the board to the screen.</param>
    /// <param name="look">The pattern, and whether the board is dark.</param>
    /// <param name="view">The part of the board in view.</param>
    /// <param name="zoom">The view's zoom.</param>
    public static void DrawPattern(CanvasDrawingSession session, BoardLook look, Bounds view, float zoom)
    {
        var grid = new Grid(view, StepAt(zoom), look.Dark ? _patternOnDark : _patternOnLight, zoom);
        if (_patterns.TryGetValue(look.Background, out var draw))
        {
            draw(session, grid);
        }
    }

    /// <summary>
    /// Shades the board beyond the workspace and draws its border when the edge is in view, so it is clear that nothing can be
    /// drawn out there.
    /// </summary>
    /// <param name="session">The session, transformed from the board to the screen.</param>
    /// <param name="look">Whether the board is dark, which takes a deeper shade.</param>
    /// <param name="view">The part of the board in view.</param>
    /// <param name="zoom">The view's zoom.</param>
    public static void DrawWorkspaceEdge(CanvasDrawingSession session, BoardLook look, Bounds view, float zoom)
    {
        if (ReachesPastTheEdge(view) == false)
        {
            return;
        }

        var shade = look.Dark ? _shadeOnDark : _shadeOnLight;
        float innerLeft = MathF.Max(view.X, -Extent), innerRight = MathF.Min(view.Right, Extent);
        Shade(session, new Bounds(view.X, view.Y, -Extent - view.X, view.Height), shade);
        Shade(session, new Bounds(Extent, view.Y, view.Right - Extent, view.Height), shade);
        Shade(session, new Bounds(innerLeft, view.Y, innerRight - innerLeft, -Extent - view.Y), shade);
        Shade(session, new Bounds(innerLeft, Extent, innerRight - innerLeft, view.Bottom - Extent), shade);
        session.DrawRectangle(-Extent, -Extent, 2 * Extent, 2 * Extent, _edge, EdgePixels / zoom);
    }

    private static float StepAt(float zoom)
    {
        var step = GridSnap.Step;
        while (step * zoom < FewestPixelsApart)
        {
            step *= 2;
        }

        return step;
    }

    private static bool ReachesPastTheEdge(Bounds view) => MathF.Min(view.X, view.Y) < -Extent || MathF.Max(view.Right, view.Bottom) > Extent;

    private static void Shade(CanvasDrawingSession session, Bounds area, Color shade)
    {
        if (area.Width > 0 && area.Height > 0)
        {
            session.FillRectangle(area.X, area.Y, area.Width, area.Height, shade);
        }
    }

    private static void DrawDots(CanvasDrawingSession session, Grid grid)
    {
        var radius = DotRadiusPixels / grid.Zoom;
        for (var across = grid.FirstAcross; across < grid.View.Right; across += grid.Step)
        {
            for (var down = grid.FirstDown; down < grid.View.Bottom; down += grid.Step)
            {
                session.FillRectangle(across - radius, down - radius, 2 * radius, 2 * radius, grid.Color);
            }
        }
    }

    private static void DrawDownLines(CanvasDrawingSession session, Grid grid)
    {
        for (var across = grid.FirstAcross; across < grid.View.Right; across += grid.Step)
        {
            session.DrawLine(across, grid.View.Y, across, grid.View.Bottom, grid.Color, 1f / grid.Zoom);
        }
    }

    private static void DrawAcrossLines(CanvasDrawingSession session, Grid grid)
    {
        for (var down = grid.FirstDown; down < grid.View.Bottom; down += grid.Step)
        {
            session.DrawLine(grid.View.X, down, grid.View.Right, down, grid.Color, 1f / grid.Zoom);
        }
    }

    private readonly record struct Grid(Bounds View, float Step, Color Color, float Zoom)
    {
        public float FirstAcross => MathF.Floor(View.X / Step) * Step;

        public float FirstDown => MathF.Floor(View.Y / Step) * Step;
    }
}
