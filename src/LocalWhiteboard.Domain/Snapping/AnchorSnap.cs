using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;

namespace LocalWhiteboard.Domain.Snapping;

/// <summary>Where the start or end of a line or arrow lands near an anchor. Distances are on the board; the caller sets the reach.</summary>
public static class AnchorSnap
{
    /// <summary>How near an anchor a start or end snaps to it, in screen pixels.</summary>
    public const float ReachPixels = 12f;

    /// <summary>How near an anchor a start or end snaps to it, on the board, at a zoom.</summary>
    /// <param name="zoom">The view's zoom.</param>
    /// <returns>The distance.</returns>
    public static float ReachOn(float zoom) => ReachPixels / zoom;

    /// <summary>The nearest anchor within reach of a point; at equal distance the frontmost object's.</summary>
    /// <param name="objects">The board's objects, backmost first.</param>
    /// <param name="point">Where the start or end is.</param>
    /// <param name="reach">How far from an anchor still snaps to it.</param>
    /// <param name="taken">An anchor that is not to be had: the one the other end is on.</param>
    /// <returns>The anchor, or null when none is within reach.</returns>
    public static AnchorHit? Nearest(IEnumerable<BoardObject> objects, (float X, float Y) point, float reach, Attachment? taken = null)
    {
        ArgumentNullException.ThrowIfNull(objects);
        AnchorHit? best = null;
        var bestDistance = reach;
        foreach (var boardObject in objects.Where(candidate => IsNear(candidate, point, reach)))
        {
            foreach (var anchor in boardObject.Anchors)
            {
                var attachment = new Attachment(boardObject.Id, anchor.Side);
                var distance = GeometryMath.Hypot(anchor.Position.X - point.X, anchor.Position.Y - point.Y);
                if (distance <= bestDistance && attachment != taken)
                {
                    best = new AnchorHit(attachment, anchor.Position);
                    bestDistance = distance;
                }
            }
        }

        return best;
    }

    /// <summary>The anchors of every object whose bounds are within reach of any of the points.</summary>
    /// <param name="objects">The board's objects.</param>
    /// <param name="points">Where the start and end are.</param>
    /// <param name="reach">How near the bounds a point must be.</param>
    /// <returns>Where those anchors are, on the board.</returns>
    public static IReadOnlyList<(float X, float Y)> Around(IEnumerable<BoardObject> objects, IReadOnlyList<(float X, float Y)> points, float reach)
    {
        ArgumentNullException.ThrowIfNull(objects);
        return [.. objects
            .Where(boardObject => points.Any(point => IsNear(boardObject, point, reach)))
            .SelectMany(boardObject => boardObject.Anchors)
            .Select(anchor => anchor.Position)];
    }

    private static bool IsNear(BoardObject boardObject, (float X, float Y) point, float reach)
    {
        var box = boardObject.Bounds;
        var outsideX = MathF.Max(MathF.Max(box.X - point.X, point.X - box.Right), 0f);
        var outsideY = MathF.Max(MathF.Max(box.Y - point.Y, point.Y - box.Bottom), 0f);
        return GeometryMath.Hypot(outsideX, outsideY) <= reach;
    }
}
