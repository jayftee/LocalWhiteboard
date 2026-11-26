using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;

namespace LocalWhiteboard.Domain.Transform;

/// <summary>Rotating a selection with the rotation handle or the quarter-rotation buttons.</summary>
public static class SelectionRotation
{
    /// <summary>Shift snaps to every 15 degrees.</summary>
    public const float SnapStep = MathF.PI / 12f;

    /// <summary>The direction from the pivot to a point, as an angle.</summary>
    /// <param name="point">The point.</param>
    /// <param name="pivot">The pivot.</param>
    /// <returns>The angle, clockwise on screen from the right.</returns>
    public static float AngleOf((float X, float Y) point, (float X, float Y) pivot) => MathF.Atan2(point.Y - pivot.Y, point.X - pivot.X);

    /// <summary>The shortest rotation from one direction to another.</summary>
    /// <param name="from">The first direction.</param>
    /// <param name="to">The second direction.</param>
    /// <returns>The rotation, in (-pi, pi].</returns>
    public static float Delta(float from, float to) => GeometryMath.NormalizeAngle(to - from);

    /// <summary>The nearest multiple of 15 degrees.</summary>
    /// <param name="radians">The angle.</param>
    /// <returns>The snapped angle.</returns>
    public static float Snapped(float radians) => MathF.Round(radians / SnapStep) * SnapStep;

    /// <summary>
    /// The rotation to apply when Shift is held. One object ends up facing a multiple of 15 degrees, by its
    /// <see cref="Direction"/>; several objects are rotated by a multiple of 15 degrees together.
    /// </summary>
    /// <param name="originals">The selection as it was when the rotation started.</param>
    /// <param name="delta">The rotation the pointer asks for.</param>
    /// <returns>The snapped rotation.</returns>
    public static float SnappedDelta(IReadOnlyList<BoardObject> originals, float delta)
    {
        ArgumentNullException.ThrowIfNull(originals);
        if (originals.Count != 1)
        {
            return Snapped(delta);
        }

        var direction = Direction(originals[0]);
        return GeometryMath.NormalizeAngle(Snapped(direction + delta) - direction);
    }

    /// <summary>Which way an object points: its angle, or for a line or arrow, which is stored straight, the way from its start to its end.</summary>
    /// <param name="boardObject">The object.</param>
    /// <returns>The direction, as an angle.</returns>
    public static float Direction(BoardObject boardObject)
    {
        ArgumentNullException.ThrowIfNull(boardObject);
        if (boardObject is not ShapeObject { IsLinear: true } line)
        {
            return boardObject.Angle;
        }

        var (start, end) = line.Ends();
        return AngleOf(end, start);
    }

    /// <summary>The objects rotated together about the middle of their selection box.</summary>
    /// <param name="originals">The selection as it was when the rotation started.</param>
    /// <param name="delta">How far to rotate.</param>
    /// <returns>The rotated copies, in the same order, or none when nothing is selected.</returns>
    public static IReadOnlyList<BoardObject> Rotate(IReadOnlyList<BoardObject> originals, float delta)
    {
        if (SelectionBox.Of(originals) is not { } box)
        {
            return [];
        }

        return [.. originals.Select(original => original.Rotated(box.Middle, delta))];
    }

    /// <summary>Whether every object lies wholly inside the workspace.</summary>
    /// <param name="objects">The objects.</param>
    /// <returns>True when none reaches past an edge.</returns>
    public static bool AllInsideWorkspace(IEnumerable<BoardObject> objects) => objects.All(boardObject => Workspace.Contains(boardObject.Bounds));
}
