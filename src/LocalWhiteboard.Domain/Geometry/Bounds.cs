namespace LocalWhiteboard.Domain.Geometry;

/// <summary>An upright box on the board: its top-left corner and its size.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">How wide the box is.</param>
/// <param name="Height">How tall the box is.</param>
public readonly record struct Bounds(float X, float Y, float Width, float Height)
{
    /// <summary>Gets the right edge.</summary>
    public float Right => X + Width;

    /// <summary>Gets the bottom edge.</summary>
    public float Bottom => Y + Height;

    /// <summary>Gets the middle of the box.</summary>
    public (float X, float Y) Middle => (X + (Width / 2), Y + (Height / 2));

    /// <summary>The smallest box that holds both boxes.</summary>
    /// <param name="first">One box.</param>
    /// <param name="second">The other box.</param>
    /// <returns>The box around both.</returns>
    public static Bounds Union(Bounds first, Bounds second)
    {
        var left = MathF.Min(first.X, second.X);
        var top = MathF.Min(first.Y, second.Y);
        return new Bounds(left, top, MathF.Max(first.Right, second.Right) - left, MathF.Max(first.Bottom, second.Bottom) - top);
    }

    /// <summary>Whether the two boxes share some area. Boxes that only touch along an edge do not.</summary>
    /// <param name="other">The other box.</param>
    /// <returns>True when the boxes overlap.</returns>
    public bool Intersects(Bounds other) => X < other.Right && Right > other.X && Y < other.Bottom && Bottom > other.Y;
}
