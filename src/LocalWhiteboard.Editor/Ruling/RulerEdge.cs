namespace LocalWhiteboard.Editor.Ruling;

/// <summary>A long edge of the ruler, which a ruled line follows.</summary>
/// <param name="Middle">The middle of the edge, on the board.</param>
/// <param name="Direction">The unit direction along the ruler.</param>
internal readonly record struct RulerEdge((float X, float Y) Middle, (float X, float Y) Direction)
{
    /// <summary>How far along the edge from its middle a point lies, kept within the ruler's length.</summary>
    /// <param name="point">The point on the board.</param>
    /// <returns>The distance along the edge.</returns>
    public float Along((float X, float Y) point)
    {
        var along = ((point.X - Middle.X) * Direction.X) + ((point.Y - Middle.Y) * Direction.Y);
        return Math.Clamp(along, -Ruler.HalfLength, Ruler.HalfLength);
    }

    /// <summary>The point on the edge a distance along it from its middle.</summary>
    /// <param name="along">The distance along the edge.</param>
    /// <returns>The point on the board.</returns>
    public (float X, float Y) At(float along) => (Middle.X + (Direction.X * along), Middle.Y + (Direction.Y * along));
}
