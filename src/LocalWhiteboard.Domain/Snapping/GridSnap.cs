using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Transform;

namespace LocalWhiteboard.Domain.Snapping;

/// <summary>
/// Where things land when snap is on. The grid is the one the background pattern draws, every <see cref="Step"/> units from
/// the origin; the workspace edges are on it too.
/// </summary>
public static class GridSnap
{
    /// <summary>The spacing of the grid. The background pattern is drawn with this same step.</summary>
    public const float Step = 40f;

    /// <summary>The nearest grid line. Halfway rounds away from zero, so the grid behaves the same either side of the origin.</summary>
    /// <param name="value">The position along one axis.</param>
    /// <returns>The snapped position.</returns>
    public static float To(float value) => MathF.Round(value / Step, MidpointRounding.AwayFromZero) * Step;

    /// <summary>The nearest grid point.</summary>
    /// <param name="point">The point.</param>
    /// <returns>The snapped point.</returns>
    public static (float X, float Y) To((float X, float Y) point) => (To(point.X), To(point.Y));

    /// <summary>
    /// The distance to move instead of <paramref name="delta"/>, so that the corner at <paramref name="origin"/> ends on a grid
    /// point. The whole selection moves by the same amount, so it keeps its shape.
    /// </summary>
    /// <param name="origin">The corner that snaps, before the move.</param>
    /// <param name="delta">How far the pointer has dragged.</param>
    /// <returns>The snapped move.</returns>
    public static (float X, float Y) Move((float X, float Y) origin, (float X, float Y) delta) =>
        (To(origin.X + delta.X) - origin.X, To(origin.Y + delta.Y) - origin.Y);

    /// <summary>
    /// Where the dragged handle goes: on the grid along the directions that handle controls (a corner both ways, a side handle
    /// across its side only). Along a direction where snapping would put it on its anchor, squashing the object flat, it is left
    /// where it is.
    /// </summary>
    /// <param name="handle">The handle being dragged.</param>
    /// <param name="point">Where the pointer has taken the handle.</param>
    /// <param name="anchor">The anchor of the resize.</param>
    /// <returns>Where the handle goes.</returns>
    public static (float X, float Y) HandlePoint(Handle handle, (float X, float Y) point, (float X, float Y) anchor)
    {
        var (fractionX, fractionY) = HandleLayout.Fractions(handle);
        return (
            fractionX == 0.5f ? point.X : AwayFromAnchor(point.X, anchor.X),
            fractionY == 0.5f ? point.Y : AwayFromAnchor(point.Y, anchor.Y));
    }

    /// <summary>
    /// The box around the objects as far as the grid is concerned: their own rotated frames, without the reach, so a shape's
    /// edge lands on the grid rather than the outside of its line.
    /// </summary>
    /// <param name="objects">The objects.</param>
    /// <returns>The box, or the empty box when there are no objects.</returns>
    public static Bounds FrameBounds(IEnumerable<BoardObject> objects)
    {
        ArgumentNullException.ThrowIfNull(objects);
        Bounds? total = null;
        foreach (var boardObject in objects)
        {
            var frame = GeometryMath.RotatedFrameBounds(boardObject.Frame, boardObject.Angle);
            total = total is null ? frame : Bounds.Union(total.Value, frame);
        }

        return total ?? default;
    }

    private static float AwayFromAnchor(float value, float anchor)
    {
        var snapped = To(value);
        return MathF.Abs(snapped - anchor) >= 1f ? snapped : value;
    }
}
