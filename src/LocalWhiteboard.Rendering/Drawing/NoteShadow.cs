using LocalWhiteboard.Domain.Geometry;

namespace LocalWhiteboard.Rendering.Drawing;

/// <summary>A note's soft shadow: translucent copies of the note, offset down the screen.</summary>
public static class NoteShadow
{
    /// <summary>Gets the layers, drawn in this order: how far each is offset, and how opaque its black is.</summary>
    public static IReadOnlyList<(float Distance, byte Alpha)> Layers { get; } = new (float, byte)[] { (4f, 18), (2.5f, 26), (1f, 34) };

    /// <summary>
    /// The direction down the screen, in the frame of a note rotated by the angle, which is drawn turned: so the offset is
    /// turned back the other way.
    /// </summary>
    /// <param name="angle">The note's angle.</param>
    /// <returns>A unit step down the screen, in the note's own frame.</returns>
    public static (float X, float Y) Down(float angle) => GeometryMath.Rotate((0f, 1f), (0f, 0f), -angle);
}
