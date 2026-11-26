using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Ruling;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>
/// Ink started at the ruler's edge: a straight line along that edge, from level with the press to level with the pointer,
/// within the ruler's length. It does not follow pen pressure, and a tap is not kept.
/// </summary>
internal sealed class RuledStrokeGesture : IGesture
{
    private const float MinLengthPixels = 2f;

    private readonly EditorSession _session;
    private readonly StrokeAppearance _appearance;
    private readonly RulerEdge _edge;
    private readonly float _startAlong;
    private PenPoint[] _points;

    /// <summary>Initializes a new instance of the <see cref="RuledStrokeGesture"/> class.</summary>
    /// <param name="session">The session to draw in.</param>
    /// <param name="kind">The ink to draw with.</param>
    /// <param name="edge">The edge the line follows.</param>
    /// <param name="press">The press.</param>
    public RuledStrokeGesture(EditorSession session, StrokeTool kind, RulerEdge edge, PointerInput press)
    {
        _session = session;
        var settings = session.Settings;
        _appearance = new StrokeAppearance(kind, settings.ColorFor(kind), settings.Width * StrokeStyle.Multiplier(kind), PressureSensitive: false);
        _edge = edge;
        _startAlong = edge.Along(session.Viewport.ToBoard(press.Position));
        var (startX, startY) = edge.At(_startAlong);
        _points = [new PenPoint(startX, startY, press.Pressure)];
    }

    /// <inheritdoc/>
    public CursorDrag Drag => CursorDrag.Tool;

    /// <inheritdoc/>
    public BoardObject? LiveObject => Stroke();

    /// <inheritdoc/>
    public IReadOnlyList<BoardObject>? ShownObjects => null;

    /// <inheritdoc/>
    public void Move(PointerInput input)
    {
        var (startX, startY) = _edge.At(_startAlong);
        var (endX, endY) = _edge.At(_edge.Along(_session.Viewport.ToBoard(input.Position)));
        _points = [new PenPoint(startX, startY, input.Pressure), new PenPoint(endX, endY, input.Pressure)];
    }

    /// <inheritdoc/>
    public void Release(PointerInput input)
    {
        if (_points is [var start, var end] && GeometryMath.Hypot(end.X - start.X, end.Y - start.Y) * _session.Viewport.View.Scale > MinLengthPixels)
        {
            _session.Board.Add(Stroke());
        }
    }

    /// <inheritdoc/>
    public void Cancel()
    {
    }

    private StrokeObject Stroke() => new(_appearance, _points);
}
