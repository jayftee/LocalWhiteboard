using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>Dragging one end of the selected line or arrow; the other end stays. Shift holds the line to a multiple of 15°.</summary>
internal sealed class LineEndGesture : HandleDragGesture
{
    private readonly LineObject _original;
    private readonly LineEnd _end;
    private readonly (float X, float Y) _fixedEnd;

    /// <summary>Initializes a new instance of the <see cref="LineEndGesture"/> class.</summary>
    /// <param name="session">The session whose only selected object is a line or arrow.</param>
    /// <param name="original">That line or arrow.</param>
    /// <param name="end">The end whose handle was pressed.</param>
    /// <param name="press">Where the press was, on the board.</param>
    public LineEndGesture(EditorSession session, LineObject original, LineEnd end, (float X, float Y) press)
        : base(session, original.PositionOf(end), press)
    {
        _original = original;
        _end = end;
        _fixedEnd = original.PositionOf(end == LineEnd.Start ? LineEnd.End : LineEnd.Start);
    }

    /// <inheritdoc/>
    protected override BoardObject MovedTo((float X, float Y) place, Modifiers modifiers) =>
        _original.WithEnd(_end, modifiers.HasFlag(Modifiers.Shift) ? AngleConstraint.Apply(_fixedEnd, place) : place).Detached(_end);

    /// <inheritdoc/>
    protected override float LengthOf(BoardObject moved)
    {
        var (start, end) = ((LineObject)moved).Ends();
        return GeometryMath.Hypot(end.X - start.X, end.Y - start.Y);
    }
}
