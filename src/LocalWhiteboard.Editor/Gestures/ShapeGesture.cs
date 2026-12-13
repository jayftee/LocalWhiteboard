using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Snapping;
using LocalWhiteboard.Domain.Transform;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>Drawing a shape: a preview follows the pointer, and it is added to the board on release.</summary>
internal sealed class ShapeGesture : IGesture
{
    private const float MinScreenLength = 4f;

    private readonly EditorSession _session;
    private readonly ShapeKind _kind;
    private readonly ShapeAppearance _appearance;
    private readonly (float X, float Y) _start;
    private SpanObject _preview;

    /// <summary>Initializes a new instance of the <see cref="ShapeGesture"/> class.</summary>
    /// <param name="session">The session to draw in.</param>
    /// <param name="press">The press, at the first corner or end.</param>
    public ShapeGesture(EditorSession session, PointerInput press)
    {
        _session = session;
        var settings = session.Settings;
        _appearance = new ShapeAppearance(settings.InkColor, settings.Width, settings.ShapeFill);
        _kind = settings.ShapeKind;
        _start = BoardPointOf(press);
        _preview = Spanning(_start);
    }

    /// <inheritdoc/>
    public CursorDrag Drag => CursorDrag.Tool;

    /// <inheritdoc/>
    public BoardObject? LiveObject => _preview;

    /// <inheritdoc/>
    public IReadOnlyList<BoardObject>? ShownObjects => null;

    /// <inheritdoc/>
    public void Move(PointerInput input)
    {
        var end = BoardPointOf(input);
        _preview = Spanning(input.Modifiers.HasFlag(Modifiers.Shift) ? Constrained(end) : end);
    }

    /// <inheritdoc/>
    public void Release(PointerInput input)
    {
        var screenLength = GeometryMath.Hypot(_preview.X2 - _preview.X1, _preview.Y2 - _preview.Y1) * _session.Viewport.View.Scale;
        if (screenLength > MinScreenLength)
        {
            _session.Board.Add(_preview);
        }
    }

    /// <inheritdoc/>
    public void Cancel()
    {
    }

    private (float X, float Y) BoardPointOf(PointerInput input)
    {
        var point = _session.Viewport.ToBoard(input.Position);
        return _session.SnapToGrid ? GridSnap.To(point) : point;
    }

    private (float X, float Y) Constrained((float X, float Y) end)
    {
        float acrossX = end.X - _start.X, acrossY = end.Y - _start.Y;
        if (_preview is LineObject)
        {
            var angle = SelectionRotation.Snapped(MathF.Atan2(acrossY, acrossX));
            var length = GeometryMath.Hypot(acrossX, acrossY);
            return (_start.X + (length * MathF.Cos(angle)), _start.Y + (length * MathF.Sin(angle)));
        }

        var side = MathF.Max(MathF.Abs(acrossX), MathF.Abs(acrossY));
        return (_start.X + (acrossX < 0 ? -side : side), _start.Y + (acrossY < 0 ? -side : side));
    }

    private SpanObject Spanning((float X, float Y) end) =>
        SpanObject.Of(_kind, new ShapeCorners(_start.X, _start.Y, end.X, end.Y), _appearance);
}
