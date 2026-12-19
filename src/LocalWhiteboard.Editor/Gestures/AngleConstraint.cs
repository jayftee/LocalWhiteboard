using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Transform;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>
/// What Shift does to a line, arrow or multi-line: the direction of a segment with one free end is held to a multiple of
/// 15°, and a node between two segments is held to a right angle.
/// </summary>
internal static class AngleConstraint
{
    /// <summary>The point as far from the fixed end as the given one, in the nearest direction Shift allows.</summary>
    /// <param name="from">The end that stays.</param>
    /// <param name="to">Where the other end would go.</param>
    /// <returns>Where the other end goes.</returns>
    public static (float X, float Y) Apply((float X, float Y) from, (float X, float Y) to)
    {
        float acrossX = to.X - from.X, acrossY = to.Y - from.Y;
        var angle = SelectionRotation.Snapped(MathF.Atan2(acrossY, acrossX));
        var length = GeometryMath.Hypot(acrossX, acrossY);
        return (from.X + (length * MathF.Cos(angle)), from.Y + (length * MathF.Sin(angle)));
    }

    /// <summary>
    /// The nearer of the two places for a node that make one of its segments horizontal and the other vertical. Neighbours
    /// level with or upright to each other have no such place, as it would be on one of them, and the point is as given.
    /// </summary>
    /// <param name="previous">The node before.</param>
    /// <param name="next">The node after.</param>
    /// <param name="to">Where the node would go.</param>
    /// <returns>Where the node goes.</returns>
    public static (float X, float Y) RightAngle((float X, float Y) previous, (float X, float Y) next, (float X, float Y) to)
    {
        if (previous.X == next.X || previous.Y == next.Y)
        {
            return to;
        }

        (float X, float Y) first = (previous.X, next.Y), second = (next.X, previous.Y);
        var toFirst = GeometryMath.Hypot(to.X - first.X, to.Y - first.Y);
        return toFirst <= GeometryMath.Hypot(to.X - second.X, to.Y - second.Y) ? first : second;
    }
}
