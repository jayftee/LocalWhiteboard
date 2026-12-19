namespace LocalWhiteboard.Domain.Objects;

/// <summary>What can be asked of either end of a line or arrow.</summary>
public static class LineEnds
{
    /// <summary>The end at the other side of the line.</summary>
    /// <param name="end">One end.</param>
    /// <returns>The other one.</returns>
    public static LineEnd Opposite(this LineEnd end) => end == LineEnd.Start ? LineEnd.End : LineEnd.Start;
}
