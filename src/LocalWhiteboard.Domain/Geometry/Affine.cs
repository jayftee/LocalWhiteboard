namespace LocalWhiteboard.Domain.Geometry;

/// <summary>
/// A move or a resize of board positions: each axis is stretched about a fixed point, then shifted. On the x axis,
/// x' = fixedX + (x - fixedX) * scaleX + shiftX, and the same on the y axis.
/// </summary>
public readonly record struct Affine
{
    private readonly (float X, float Y) _fixed;
    private readonly (float X, float Y) _shift;

    private Affine((float X, float Y) fixedPoint, (float X, float Y) scale, (float X, float Y) shift)
    {
        _fixed = fixedPoint;
        (ScaleX, ScaleY) = scale;
        _shift = shift;
    }

    /// <summary>Gets how much the x axis is stretched.</summary>
    public float ScaleX { get; }

    /// <summary>Gets how much the y axis is stretched.</summary>
    public float ScaleY { get; }

    /// <summary>A move by the given distances, with no stretch.</summary>
    /// <param name="shiftX">How far to move along x.</param>
    /// <param name="shiftY">How far to move along y.</param>
    /// <returns>The move.</returns>
    public static Affine Translate(float shiftX, float shiftY) => new((0, 0), (1, 1), (shiftX, shiftY));

    /// <summary>A resize that leaves the opposite shape handle, the point (oppositeX, oppositeY), where it is.</summary>
    /// <param name="oppositeX">The opposite shape handle's x.</param>
    /// <param name="oppositeY">The opposite shape handle's y.</param>
    /// <param name="scaleX">How much to stretch the x axis.</param>
    /// <param name="scaleY">How much to stretch the y axis.</param>
    /// <returns>The resize.</returns>
    public static Affine Scale(float oppositeX, float oppositeY, float scaleX, float scaleY) => new((oppositeX, oppositeY), (scaleX, scaleY), (0, 0));

    /// <summary>Where an x position goes.</summary>
    /// <param name="value">The x position.</param>
    /// <returns>The new x position.</returns>
    public float MapX(float value) => _fixed.X + ((value - _fixed.X) * ScaleX) + _shift.X;

    /// <summary>Where a y position goes.</summary>
    /// <param name="value">The y position.</param>
    /// <returns>The new y position.</returns>
    public float MapY(float value) => _fixed.Y + ((value - _fixed.Y) * ScaleY) + _shift.Y;
}
