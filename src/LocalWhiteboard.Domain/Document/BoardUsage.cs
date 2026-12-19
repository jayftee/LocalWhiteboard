using LocalWhiteboard.Domain.Objects;

namespace LocalWhiteboard.Domain.Document;

/// <summary>What a list of objects costs against the limits.</summary>
/// <param name="Objects">How many objects there are.</param>
/// <param name="Points">How many pen points there are over all strokes.</param>
/// <param name="SurplusNodes">How many nodes multi-lines hold past the most one may, added up over all of them.</param>
public readonly record struct BoardUsage(int Objects, long Points, long SurplusNodes = 0)
{
    /// <summary>What the objects cost.</summary>
    /// <param name="objects">The objects.</param>
    /// <returns>Their count, their pen points and their surplus nodes.</returns>
    public static BoardUsage Of(IReadOnlyList<BoardObject> objects)
    {
        ArgumentNullException.ThrowIfNull(objects);
        long points = 0, surplusNodes = 0;
        foreach (var boardObject in objects)
        {
            if (boardObject is StrokeObject stroke)
            {
                points += stroke.Points.Count;
            }
            else if (boardObject is MultiLineObject multiLine)
            {
                surplusNodes += Math.Max(0, multiLine.Nodes.Count - 2 - BoardLimits.MaxNodesBetweenEnds);
            }
        }

        return new BoardUsage(objects.Count, points, surplusNodes);
    }
}
