using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;

namespace LocalWhiteboard.Editor.Viewing;

/// <summary>
/// How much detail a view of the board is drawn with. A crowded view is drawn coarser while it moves, and a very crowded one
/// always, so panning stays smooth; a full-detail redraw follows once the view stops.
/// </summary>
public static class LevelOfDetail
{
    /// <summary>A view with more objects than this in it is crowded.</summary>
    public const int CrowdedFrom = 1_500;

    /// <summary>A view with more objects than this in it is very crowded.</summary>
    public const int VeryCrowdedFrom = 6_000;

    private const float Full = 1f;
    private const float Coarse = 6f;
    private const float Coarsest = 12f;

    /// <summary>Gets how long the view counts as moving after it last changed.</summary>
    public static TimeSpan MovingFor { get; } = TimeSpan.FromMilliseconds(250);

    /// <summary>Gets how long after the view last changed it is redrawn in full detail.</summary>
    public static TimeSpan RefineAfter { get; } = MovingFor + TimeSpan.FromMilliseconds(60);

    /// <summary>
    /// The detail to draw a still view with: full detail unless it is very crowded. Detail 1 is full detail, and bigger numbers
    /// let larger strokes be drawn as simple sketches.
    /// </summary>
    /// <param name="objectsInView">How many objects the view shows, as <see cref="Crowding"/> counts them.</param>
    /// <returns>The detail.</returns>
    public static float WhileStill(int objectsInView) => objectsInView <= VeryCrowdedFrom ? Full : Coarse;

    /// <summary>The detail to draw a moving view with: coarse when it is crowded, and coarsest when it is very crowded.</summary>
    /// <param name="objectsInView">How many objects the view shows, as <see cref="Crowding"/> counts them.</param>
    /// <returns>The detail.</returns>
    public static float WhileMoving(int objectsInView) => objectsInView switch
    {
        <= CrowdedFrom => Full,
        <= VeryCrowdedFrom => Coarse,
        _ => Coarsest,
    };

    /// <summary>How many objects touch the visible area. A board too small ever to be crowded is not counted, and gives 0.</summary>
    /// <param name="objects">All the objects on the board.</param>
    /// <param name="visibleArea">The part of the board the canvas shows.</param>
    /// <returns>The number of objects in view, or 0.</returns>
    public static int Crowding(IReadOnlyCollection<BoardObject> objects, Bounds visibleArea)
    {
        ArgumentNullException.ThrowIfNull(objects);
        return CanBeCoarse(objects.Count) ? objects.Count(boardObject => boardObject.Bounds.Intersects(visibleArea)) : 0;
    }

    /// <summary>Whether a board this size can ever be drawn coarse, and so ever needs a full-detail redraw.</summary>
    /// <param name="objectCount">How many objects the board has.</param>
    /// <returns>True when it has more than <see cref="CrowdedFrom"/>.</returns>
    public static bool CanBeCoarse(int objectCount) => objectCount > CrowdedFrom;
}
