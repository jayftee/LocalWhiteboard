using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;

namespace LocalWhiteboard.Domain.Tests.Support;

/// <summary>Drags one handle of a single object the way a resize handle does, without the editor: the opposite shape handle stays put.</summary>
internal static class HandleDrag
{
    /// <summary>Drags the handle at the given fractions of the frame by a distance along the board.</summary>
    /// <param name="specimen">The object.</param>
    /// <param name="handle">The handle's fractions of the frame's width and height: 0, 0.5 or 1 each.</param>
    /// <param name="distance">How far the pointer moves, on the board.</param>
    /// <returns>The resized object.</returns>
    public static BoardObject By(BoardObject specimen, (float X, float Y) handle, (float X, float Y) distance)
    {
        var opposite = Specimens.FrameCorner(specimen, (1 - handle.X, 1 - handle.Y));
        var place = Specimens.FrameCorner(specimen, handle);
        return specimen.Resized(opposite, (place.X + distance.X, place.Y + distance.Y), Kept(handle));
    }

    /// <summary>Drags the handle at the given fractions of the frame by a distance along the object's own sides.</summary>
    /// <param name="specimen">The object.</param>
    /// <param name="handle">The handle's fractions of the frame's width and height: 0, 0.5 or 1 each.</param>
    /// <param name="distance">How far the pointer moves, along the object's own width and height.</param>
    /// <returns>The resized object.</returns>
    public static BoardObject Along(BoardObject specimen, (float X, float Y) handle, (float X, float Y) distance) =>
        By(specimen, handle, GeometryMath.Rotate(distance, (0, 0), specimen.Angle));

    private static KeptDimension Kept((float X, float Y) handle) => handle switch
    {
        (0.5f, _) => KeptDimension.Width,
        (_, 0.5f) => KeptDimension.Height,
        _ => KeptDimension.None,
    };
}
