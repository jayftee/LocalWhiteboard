using LocalWhiteboard.Domain.Geometry;

namespace LocalWhiteboard.Rendering.Drawing;

/// <summary>
/// Level of detail: an object only a few pixels across cannot show its shape, so it is skipped, or a stroke is drawn as a
/// dot or a sketch. Sizes are in screen pixels; a detail above 1 draws bigger strokes coarsely too.
/// </summary>
public static class DetailLevel
{
    private const float InvisiblePixels = 0.4f;
    private const float DotPixels = 2.5f;
    private const float SketchPixels = 14f;

    /// <summary>Whether an object is too small on screen to be drawn at all.</summary>
    /// <param name="bounds">The object's box on the board.</param>
    /// <param name="zoom">How many screen pixels one board unit covers.</param>
    /// <returns>True when its longer side is under 0.4 pixels.</returns>
    public static bool IsTooSmallToSee(Bounds bounds, float zoom) => OnScreen(bounds, zoom) < InvisiblePixels;

    /// <summary>How much of a stroke to draw.</summary>
    /// <param name="bounds">The stroke's box on the board.</param>
    /// <param name="zoom">How many screen pixels one board unit covers.</param>
    /// <param name="detail">1 for full detail; larger draws coarser.</param>
    /// <returns>A dot under 2.5 pixels, a sketch under 14, otherwise the full stroke, each scaled by the detail.</returns>
    public static StrokeLook StrokeLookFor(Bounds bounds, float zoom, float detail)
    {
        var pixels = OnScreen(bounds, zoom);
        if (pixels < DotPixels * detail)
        {
            return StrokeLook.Dot;
        }

        return pixels < SketchPixels * detail ? StrokeLook.Sketch : StrokeLook.Full;
    }

    /// <summary>The side of a stroke drawn as a dot: its width, but never smaller than about a pixel.</summary>
    /// <param name="width">The stroke's line width.</param>
    /// <param name="zoom">How many screen pixels one board unit covers.</param>
    /// <returns>The side on the board.</returns>
    public static float DotSize(float width, float zoom) => MathF.Max(width, 1.2f / zoom);

    /// <summary>The thickness of a stroke drawn as a sketch: its width, but never thinner than a pixel.</summary>
    /// <param name="width">The stroke's line width.</param>
    /// <param name="zoom">How many screen pixels one board unit covers.</param>
    /// <returns>The thickness on the board.</returns>
    public static float SketchThickness(float width, float zoom) => MathF.Max(width, 1f / zoom);

    private static float OnScreen(Bounds bounds, float zoom) => MathF.Max(bounds.Width, bounds.Height) * zoom;
}
