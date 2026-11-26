using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>
/// A press with the Text, Note or Image tool. It acts on release, at the press point, so that the edit box or the file picker
/// does not fight the pointer for focus.
/// </summary>
internal sealed class PlaceGesture : IGesture
{
    private readonly (float X, float Y) _point;
    private readonly Action<(float X, float Y)> _place;

    /// <summary>Initializes a new instance of the <see cref="PlaceGesture"/> class.</summary>
    /// <param name="session">The session to place in.</param>
    /// <param name="press">The press.</param>
    /// <param name="place">What the release does at the press point, on the board.</param>
    public PlaceGesture(EditorSession session, PointerInput press, Action<(float X, float Y)> place)
    {
        _point = session.Viewport.ToBoard(press.Position);
        _place = place;
    }

    /// <inheritdoc/>
    public CursorDrag Drag => CursorDrag.Tool;

    /// <inheritdoc/>
    public BoardObject? LiveObject => null;

    /// <inheritdoc/>
    public IReadOnlyList<BoardObject>? ShownObjects => null;

    /// <inheritdoc/>
    public void Move(PointerInput input)
    {
    }

    /// <inheritdoc/>
    public void Release(PointerInput input) => _place(_point);

    /// <inheritdoc/>
    public void Cancel()
    {
    }
}
