using LocalWhiteboard.Domain.Geometry;

namespace LocalWhiteboard.Domain.Transform;

/// <summary>Distributing: spacing boxes along one direction so that the gaps between neighbours are equal.</summary>
public static class Distribution
{
    private const float NegligibleShift = 0.01f;

    /// <summary>
    /// How far each box moves. The first end, the one that starts furthest left or highest, and the last end, the one of the
    /// others that ends furthest right or lowest, stay. The rest are placed between them in the order of their middles with
    /// equal gaps, which are negative when the boxes do not fit.
    /// </summary>
    /// <param name="boxesBackmostFirst">At least three boxes, in stacking order, which settles ties.</param>
    /// <param name="direction">The direction to space them along.</param>
    /// <returns>The shift across and down for each box, in the order given.</returns>
    public static IReadOnlyList<(float X, float Y)> ShiftsFor(IReadOnlyList<Bounds> boxesBackmostFirst, DistributeDirection direction)
    {
        ArgumentNullException.ThrowIfNull(boxesBackmostFirst);
        if (boxesBackmostFirst.Count < 3)
        {
            throw new ArgumentException("It takes at least three boxes to distribute.", nameof(boxesBackmostFirst));
        }

        var across = direction switch
        {
            DistributeDirection.Horizontal => true,
            DistributeDirection.Vertical => false,
            _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, "Not a direction."),
        };

        List<(float Start, float Length)> spans = [.. boxesBackmostFirst.Select(box => across ? (box.X, box.Width) : (box.Y, box.Height))];
        var indexes = Enumerable.Range(0, spans.Count).ToList();
        var first = indexes.MinBy(index => spans[index].Start);
        var last = indexes.Where(index => index != first).Reverse().MaxBy(index => spans[index].Start + spans[index].Length);
        var room = spans[last].Start + spans[last].Length - spans[first].Start;
        var gap = (room - spans.Sum(span => span.Length)) / (spans.Count - 1);

        var shifts = new (float X, float Y)[spans.Count];
        var next = spans[first].Start + spans[first].Length + gap;
        foreach (var index in indexes.Where(index => index != first && index != last).OrderBy(index => spans[index].Start + (spans[index].Length / 2)))
        {
            var shift = next - spans[index].Start;
            if (MathF.Abs(shift) > NegligibleShift)
            {
                shifts[index] = across ? (shift, 0f) : (0f, shift);
            }

            next += spans[index].Length + gap;
        }

        return shifts;
    }
}
