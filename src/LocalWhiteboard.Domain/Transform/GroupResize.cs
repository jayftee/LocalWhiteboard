using LocalWhiteboard.Domain.Geometry;

namespace LocalWhiteboard.Domain.Transform;

/// <summary>Resizing several objects at once by a handle of their shared box: everything is scaled along the screen's axes.</summary>
public static class GroupResize
{
    private const float SmallestScale = 0.05f;

    /// <summary>How far the pointer was from the handle's place on the box when it was pressed.</summary>
    /// <param name="box">The selection's upright box.</param>
    /// <param name="handle">The handle pressed.</param>
    /// <param name="press">Where the press was, on the board.</param>
    /// <returns>The offset from the handle's place to the press.</returns>
    public static (float X, float Y) GrabOffset(Bounds box, Handle handle, (float X, float Y) press)
    {
        var (placeX, placeY) = Place(box, HandleLayout.Fractions(handle));
        return (press.X - placeX, press.Y - placeY);
    }

    /// <summary>
    /// The scaling that moves the handle to the pointer and leaves the anchor where it is. A side handle scales one way only.
    /// The box never shrinks below a twentieth of its size, so nothing flips.
    /// </summary>
    /// <param name="box">The selection's upright box when the handle was pressed.</param>
    /// <param name="handle">The handle being dragged.</param>
    /// <param name="grab">The offset <see cref="GrabOffset"/> gave when the handle was pressed.</param>
    /// <param name="dragged">Where the pointer is now, on the board.</param>
    /// <param name="proportion">Whether a corner handle scales both ways the same; a side handle ignores it.</param>
    /// <returns>The scaling.</returns>
    public static Affine Scale(Bounds box, Handle handle, (float X, float Y) grab, (float X, float Y) dragged, Proportion proportion)
    {
        var (fractionX, fractionY) = HandleLayout.Fractions(handle);
        var (anchorX, anchorY) = Place(box, HandleLayout.OppositeFractions(handle));
        var scaleX = AxisScale(fractionX, dragged.X - grab.X - anchorX, box.Width);
        var scaleY = AxisScale(fractionY, dragged.Y - grab.Y - anchorY, box.Height);
        if (proportion == Proportion.Kept && HandleLayout.IsCorner(handle))
        {
            scaleX = scaleY = MathF.Max(scaleX, scaleY);
        }

        return Affine.Scale(anchorX, anchorY, scaleX, scaleY);
    }

    private static (float X, float Y) Place(Bounds box, (float X, float Y) fraction) => (box.X + (box.Width * fraction.X), box.Y + (box.Height * fraction.Y));

    private static float AxisScale(float fraction, float fromAnchor, float length) => fraction switch
    {
        0.5f => 1f,
        1f => MathF.Max(SmallestScale, fromAnchor / MathF.Max(length, 1f)),
        _ => MathF.Max(SmallestScale, -fromAnchor / MathF.Max(length, 1f)),
    };
}
