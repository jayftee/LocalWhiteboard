using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>
/// Drawing a lasso loop. On release, a stroke is picked when any of its points is inside the loop, and any other object when
/// its middle or a corner of its bounds is. What is picked is added to the selection. When anything is picked, the tool
/// switches to Select.
/// </summary>
internal sealed class LassoGesture : IGesture
{
    private const float MinStepPixels = 2f;
    private const int MinLoopPoints = 3;

    private readonly EditorSession _session;
    private readonly List<(float X, float Y)> _loopPoints = [];

    /// <summary>Initializes a new instance of the <see cref="LassoGesture"/> class.</summary>
    /// <param name="session">The session to select in.</param>
    /// <param name="start">Where the press was, on the board: the loop's first point.</param>
    public LassoGesture(EditorSession session, (float X, float Y) start)
    {
        _session = session;
        _loopPoints.Add(start);
    }

    /// <summary>Gets the loop so far, on the board.</summary>
    public IReadOnlyList<(float X, float Y)> Loop => _loopPoints;

    /// <inheritdoc/>
    public CursorDrag Drag => CursorDrag.Tool;

    /// <inheritdoc/>
    public bool EscapeCancels => true;

    /// <inheritdoc/>
    public BoardObject? LiveObject => null;

    /// <inheritdoc/>
    public IReadOnlyList<BoardObject>? ShownObjects => null;

    /// <inheritdoc/>
    public void Move(PointerInput input)
    {
        var point = _session.Viewport.ToBoard(input.Position);
        var last = _loopPoints[^1];
        if (GeometryMath.Hypot(point.X - last.X, point.Y - last.Y) > MinStepPixels / _session.Viewport.View.Scale)
        {
            _loopPoints.Add(point);
        }
    }

    /// <inheritdoc/>
    public void Release(PointerInput input)
    {
        if (_loopPoints.Count < MinLoopPoints)
        {
            return;
        }

        var selection = _session.Selection;
        var pickedObjects = _session.Board.Objects.Where(IsPicked).ToList();
        foreach (var boardObject in pickedObjects)
        {
            selection.Add(_session.OutermostIdOf(boardObject.Id));
        }

        if (pickedObjects.Count > 0)
        {
            _session.SetTool(SelectTool.Instance);
        }
        else
        {
            _session.SelectionChanged();
        }
    }

    /// <inheritdoc/>
    public void Cancel()
    {
    }

    private static IEnumerable<(float X, float Y)> MiddleAndCorners(Bounds box) =>
        [box.Middle, (box.X, box.Y), (box.Right, box.Y), (box.X, box.Bottom), (box.Right, box.Bottom)];

    private bool IsPicked(BoardObject boardObject)
    {
        var points = boardObject is StrokeObject stroke
            ? stroke.WorldPoints().Select(point => (point.X, point.Y))
            : MiddleAndCorners(boardObject.Bounds);
        return points.Any(point => GeometryMath.PointInPolygon(point, _loopPoints));
    }
}
