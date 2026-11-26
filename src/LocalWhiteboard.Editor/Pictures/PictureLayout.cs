using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;

namespace LocalWhiteboard.Editor.Pictures;

/// <summary>
/// How a set of objects fits on a picture of them (the PNG export and Copy as picture): a margin all round, drawn at twice the
/// size when that fits, smaller when the objects are so big that the picture would pass the largest allowed side.
/// </summary>
/// <param name="Scale">How many pixels a board unit becomes.</param>
/// <param name="Width">The picture's width, in pixels.</param>
/// <param name="Height">The picture's height, in pixels.</param>
/// <param name="OffsetX">What to add to a board x before scaling.</param>
/// <param name="OffsetY">What to add to a board y before scaling.</param>
public readonly record struct PictureLayout(float Scale, int Width, int Height, float OffsetX, float OffsetY)
{
    /// <summary>Empty space round the objects, in board units before scaling.</summary>
    public const float Margin = 40f;

    /// <summary>Small boards are drawn at twice the size so the picture stays sharp when it is enlarged.</summary>
    public const float LargestScale = 2f;

    /// <summary>Lays out a picture of everything inside a box.</summary>
    /// <param name="box">The box round everything to be drawn.</param>
    /// <param name="largestSide">The most pixels the picture may have across or down.</param>
    /// <returns>The layout.</returns>
    public static PictureLayout Of(Bounds box, float largestSide)
    {
        float width = box.Width + (2 * Margin), height = box.Height + (2 * Margin);
        var scale = MathF.Min(LargestScale, MathF.Min(largestSide / width, largestSide / height));
        return new PictureLayout(
            scale,
            (int)MathF.Ceiling(width * scale),
            (int)MathF.Ceiling(height * scale),
            -box.X + Margin,
            -box.Y + Margin);
    }

    /// <summary>What Copy as picture copies: the selection if there is one, otherwise the whole board.</summary>
    /// <param name="selectedObjects">The selected objects.</param>
    /// <param name="boardObjects">Every object on the board.</param>
    /// <returns>The objects to copy.</returns>
    public static IReadOnlyList<BoardObject> ObjectsToCopy(IReadOnlyList<BoardObject> selectedObjects, IReadOnlyList<BoardObject> boardObjects)
    {
        ArgumentNullException.ThrowIfNull(selectedObjects);
        return selectedObjects.Count > 0 ? selectedObjects : boardObjects;
    }
}
