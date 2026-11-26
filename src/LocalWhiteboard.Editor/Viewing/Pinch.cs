using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Viewing;

/// <summary>
/// A two-finger pinch on the canvas. The zoom follows how far apart the fingers are compared with when they touched down, and
/// the board point that was first under their midpoint stays under it.
/// </summary>
public sealed class Pinch
{
    private readonly Viewport _viewport;
    private readonly float _startScale;
    private readonly float _startDistance;
    private readonly (float X, float Y) _anchor;

    /// <summary>Initializes a new instance of the <see cref="Pinch"/> class.</summary>
    /// <param name="viewport">The view the pinch moves.</param>
    /// <param name="first">Where the first finger touched down, in screen units.</param>
    /// <param name="second">Where the second finger touched down, in screen units.</param>
    internal Pinch(Viewport viewport, (float X, float Y) first, (float X, float Y) second)
    {
        _viewport = viewport;
        _startScale = viewport.View.Scale;
        _startDistance = Spread(first, second);
        var (middleX, middleY) = Midpoint(first, second);
        _anchor = ((middleX - viewport.View.PanX) / _startScale, (middleY - viewport.View.PanY) / _startScale);
    }

    /// <summary>Moves the view to follow the fingers.</summary>
    /// <param name="first">Where the first finger is now.</param>
    /// <param name="second">Where the second finger is now.</param>
    public void Move((float X, float Y) first, (float X, float Y) second)
    {
        var scale = Math.Clamp(_startScale * Spread(first, second) / _startDistance, Viewport.MinScale, Viewport.MaxScale);
        var (middleX, middleY) = Midpoint(first, second);
        _viewport.Set(new BoardView(middleX - (_anchor.X * scale), middleY - (_anchor.Y * scale), scale));
    }

    private static float Spread((float X, float Y) first, (float X, float Y) second) =>
        MathF.Max(GeometryMath.Hypot(second.X - first.X, second.Y - first.Y), 1f);

    private static (float X, float Y) Midpoint((float X, float Y) first, (float X, float Y) second) =>
        ((first.X + second.X) / 2, (first.Y + second.Y) / 2);
}
