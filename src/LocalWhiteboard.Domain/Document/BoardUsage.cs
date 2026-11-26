using LocalWhiteboard.Domain.Objects;

namespace LocalWhiteboard.Domain.Document;

/// <summary>What a list of objects costs against the limits.</summary>
/// <param name="Objects">How many objects there are.</param>
/// <param name="Points">How many pen points there are over all strokes.</param>
public readonly record struct BoardUsage(int Objects, long Points)
{
    /// <summary>What the objects cost.</summary>
    /// <param name="objects">The objects.</param>
    /// <returns>Their count and their pen points.</returns>
    public static BoardUsage Of(IReadOnlyList<BoardObject> objects)
    {
        ArgumentNullException.ThrowIfNull(objects);
        long points = 0;
        foreach (var boardObject in objects)
        {
            if (boardObject is StrokeObject stroke)
            {
                points += stroke.Points.Count;
            }
        }

        return new BoardUsage(objects.Count, points);
    }
}
