using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;

namespace LocalWhiteboard.Domain.Transform;

/// <summary>Resizing one object by a handle, along its own sides whatever its angle.</summary>
public static class HandleResize
{
    /// <summary>Where the point of the object's frame at these fractions is on the board.</summary>
    /// <param name="boardObject">The object.</param>
    /// <param name="fraction">The fractions of the frame's width and height (0, 0 is its top-left corner).</param>
    /// <returns>The point on the board.</returns>
    public static (float X, float Y) FrameCorner(BoardObject boardObject, (float X, float Y) fraction)
    {
        ArgumentNullException.ThrowIfNull(boardObject);
        var frame = boardObject.Frame;
        return GeometryMath.Rotate((frame.X + (frame.Width * fraction.X), frame.Y + (frame.Height * fraction.Y)), boardObject.Middle, boardObject.Angle);
    }

    /// <summary>
    /// How far the pointer was from the handle's place on the frame when the handle was pressed. The handles are drawn a little
    /// outside the frame, past the reach, so the drag keeps that distance instead of jumping.
    /// </summary>
    /// <param name="boardObject">The object.</param>
    /// <param name="handle">The handle pressed.</param>
    /// <param name="press">Where the press was, on the board.</param>
    /// <returns>The offset from the handle's place on the frame to the press.</returns>
    public static (float X, float Y) GrabOffset(BoardObject boardObject, Handle handle, (float X, float Y) press)
    {
        var place = FrameCorner(boardObject, HandleLayout.Fractions(handle));
        return (press.X - place.X, press.Y - place.Y);
    }

    /// <summary>The object resized by dragging a handle to the pointer.</summary>
    /// <param name="original">The object as it was when the handle was pressed.</param>
    /// <param name="handle">The handle being dragged.</param>
    /// <param name="grab">The offset <see cref="GrabOffset"/> gave when the handle was pressed.</param>
    /// <param name="dragged">Where the pointer is now, on the board.</param>
    /// <param name="proportion">Whether a corner handle keeps the frame's shape; a side handle changes one dimension regardless.</param>
    /// <returns>The resized copy.</returns>
    public static BoardObject Resize(BoardObject original, Handle handle, (float X, float Y) grab, (float X, float Y) dragged, Proportion proportion)
    {
        var opposite = FrameCorner(original, HandleLayout.OppositeFractions(handle));
        var place = (X: dragged.X - grab.X, Y: dragged.Y - grab.Y);
        var frame = original.Frame;
        if (proportion == Proportion.Kept && HandleLayout.IsCorner(handle) && frame.Width > 0 && frame.Height > 0)
        {
            place = ProportionalPlace(original, opposite, place);
        }

        return original.Resized(opposite, place, HandleLayout.Kept(handle));
    }

    private static (float X, float Y) ProportionalPlace(BoardObject original, (float X, float Y) opposite, (float X, float Y) place)
    {
        var frame = original.Frame;
        var (localX, localY) = GeometryMath.Rotate(place, opposite, -original.Angle);
        float dx = localX - opposite.X, dy = localY - opposite.Y;
        var scale = MathF.Max(MathF.Abs(dx) / frame.Width, MathF.Abs(dy) / frame.Height);
        var kept = (opposite.X + (Sign(dx) * scale * frame.Width), opposite.Y + (Sign(dy) * scale * frame.Height));
        return GeometryMath.Rotate(kept, opposite, original.Angle);
    }

    private static float Sign(float value) => value < 0 ? -1 : 1;
}
