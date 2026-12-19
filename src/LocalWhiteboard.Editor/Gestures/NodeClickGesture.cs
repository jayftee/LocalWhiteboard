using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>
/// A press while a multi-line is being drawn: the release places the next node, wherever the pointer went in between. The
/// drawing itself shows the line as the pointer moves.
/// </summary>
internal sealed class NodeClickGesture : IGesture
{
    private readonly EditorSession _session;

    /// <summary>Initializes a new instance of the <see cref="NodeClickGesture"/> class.</summary>
    /// <param name="session">The session whose multi-line is being drawn.</param>
    public NodeClickGesture(EditorSession session) => _session = session;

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
    public void Release(PointerInput input) => _session.Drawing.Click(input);

    /// <inheritdoc/>
    public void Cancel()
    {
    }
}
