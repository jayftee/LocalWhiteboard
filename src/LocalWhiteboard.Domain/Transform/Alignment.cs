using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;

namespace LocalWhiteboard.Domain.Transform;

/// <summary>Aligning: moving a box so its edge or middle lines up with the same edge or middle of a target, by bounds.</summary>
public static class Alignment
{
    /// <summary>How far a box moves to line up with the target: only across, or only down.</summary>
    /// <param name="bounds">The box that moves.</param>
    /// <param name="target">The box it lines up with.</param>
    /// <param name="edge">Which edge or middle lines up.</param>
    /// <returns>The shift across and down.</returns>
    public static (float X, float Y) ShiftFor(Bounds bounds, Bounds target, AlignEdge edge) => edge switch
    {
        AlignEdge.Left => (target.X - bounds.X, 0f),
        AlignEdge.Center => (target.Middle.X - bounds.Middle.X, 0f),
        AlignEdge.Right => (target.Right - bounds.Right, 0f),
        AlignEdge.Top => (0f, target.Y - bounds.Y),
        AlignEdge.Middle => (0f, target.Middle.Y - bounds.Middle.Y),
        AlignEdge.Bottom => (0f, target.Bottom - bounds.Bottom),
        _ => throw new ArgumentOutOfRangeException(nameof(edge), edge, "Not an edge or middle."),
    };

    /// <summary>A copy of an object moved so its bounds line up with the target.</summary>
    /// <param name="boardObject">The object.</param>
    /// <param name="target">The box it lines up with.</param>
    /// <param name="edge">Which edge or middle lines up.</param>
    /// <returns>The moved copy, keeping its id and angle.</returns>
    public static BoardObject Aligned(BoardObject boardObject, Bounds target, AlignEdge edge)
    {
        ArgumentNullException.ThrowIfNull(boardObject);
        var (across, down) = ShiftFor(boardObject.Bounds, target, edge);
        return boardObject.Transformed(Affine.Translate(across, down));
    }
}
