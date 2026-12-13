using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Transform;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>What Shift does to a line or arrow: its direction is held to a multiple of 15°.</summary>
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
}
