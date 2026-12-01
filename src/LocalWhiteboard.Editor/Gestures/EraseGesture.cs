using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>
/// Erasing: a working copy of the board loses whatever the ring touches, and every object in the same outermost group, and
/// is committed on release.
/// </summary>
internal sealed class EraseGesture : IGesture
{
    private const float RingRadiusPixels = 14f;

    private readonly EditorSession _session;
    private readonly List<BoardObject> _keptObjects;
    private bool _erasedAny;

    /// <summary>Initializes a new instance of the <see cref="EraseGesture"/> class.</summary>
    /// <param name="session">The session to erase in.</param>
    /// <param name="press">The press, which erases at once.</param>
    public EraseGesture(EditorSession session, PointerInput press)
    {
        _session = session;
        _keptObjects = [.. session.Board.Objects];
        EraseAt(press.Position);
    }

    /// <inheritdoc/>
    public CursorDrag Drag => CursorDrag.Tool;

    /// <inheritdoc/>
    public BoardObject? LiveObject => null;

    /// <inheritdoc/>
    public IReadOnlyList<BoardObject>? ShownObjects => _keptObjects;

    /// <inheritdoc/>
    public void Move(PointerInput input) => EraseAt(input.Position);

    /// <inheritdoc/>
    public void Release(PointerInput input)
    {
        if (_erasedAny)
        {
            _session.Board.Commit([.. _keptObjects]);
        }
    }

    /// <inheritdoc/>
    public void Cancel()
    {
    }

    private void EraseAt((float X, float Y) screen)
    {
        var point = _session.Viewport.ToBoard(screen);
        var radius = RingRadiusPixels / _session.Viewport.View.Scale;
        var grouping = _session.Board.Grouping;
        var erasedIds = _keptObjects
            .Where(boardObject => boardObject.HitTest(point, radius))
            .SelectMany(boardObject => grouping.ObjectIdsIn(grouping.OutermostOf(boardObject.Id)))
            .ToHashSet();
        if (_keptObjects.RemoveAll(boardObject => erasedIds.Contains(boardObject.Id)) > 0)
        {
            _erasedAny = true;
        }
    }
}
