using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>Drawing a stroke: the points follow the pointer, and the stroke is added to the board on release.</summary>
internal sealed class DrawGesture : IGesture
{
    private const float MinStepPixels = 0.8f;
    private const string FullStrokeNotice = "This stroke has reached its maximum length. Lift the pen and start a new one.";

    private readonly EditorSession _session;
    private readonly StrokeAppearance _appearance;
    private readonly List<PenPoint> _points = [];

    /// <summary>Initializes a new instance of the <see cref="DrawGesture"/> class.</summary>
    /// <param name="session">The session to draw in.</param>
    /// <param name="kind">The ink to draw with.</param>
    /// <param name="press">The press, where the stroke starts.</param>
    public DrawGesture(EditorSession session, StrokeTool kind, PointerInput press)
    {
        _session = session;
        var settings = session.Settings;
        var followsPressure = press.Device == PointerDevice.Pen && kind == StrokeTool.Pen;
        _appearance = new StrokeAppearance(kind, settings.ColorFor(kind), settings.Width * StrokeStyle.Multiplier(kind), followsPressure);
        _points.Add(ToPenPoint(press.Position, press.Pressure));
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
        if (input.Modifiers.HasFlag(Modifiers.Shift))
        {
            _points.RemoveRange(1, _points.Count - 1);
            _points.Add(ToPenPoint(input.Position, input.Pressure));
            return;
        }

        var minStep = MinStepPixels / _session.Viewport.View.Scale;
        foreach (var sample in SamplesOf(input))
        {
            if (_points.Count >= BoardLimits.MaxPointsPerStroke)
            {
                _session.Notifier.Notify(FullStrokeNotice, NoticeSeverity.Warning);
                break;
            }

            var point = ToPenPoint(sample.Position, sample.Pressure);
            var last = _points[^1];
            if (GeometryMath.Hypot(point.X - last.X, point.Y - last.Y) > minStep)
            {
                _points.Add(point);
            }
        }
    }

    /// <inheritdoc/>
    public void Release(PointerInput input) => _session.Board.Add(Stroke());

    /// <inheritdoc/>
    public void Cancel()
    {
    }

    private static IReadOnlyList<PointerSample> SamplesOf(PointerInput input) =>
        input.Samples.Count > 0 ? input.Samples : [new PointerSample(input.Position, input.Pressure)];

    private StrokeObject Stroke() => new(_appearance, [.. _points]);

    private PenPoint ToPenPoint((float X, float Y) screen, float pressure)
    {
        var (boardX, boardY) = _session.Viewport.ToBoard(screen);
        return new PenPoint(boardX, boardY, pressure);
    }
}
