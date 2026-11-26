using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Gestures;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Tools;

/// <summary>The Lasso tool: drawing a loop selects what it surrounds, then switches to Select.</summary>
public sealed class LassoTool : ITool
{
    private LassoTool()
    {
    }

    /// <summary>Gets the Lasso tool.</summary>
    public static LassoTool Instance { get; } = new();

    /// <inheritdoc/>
    public CursorKind Cursor => CursorKind.Cross;

    /// <inheritdoc/>
    public bool ClearsSelection => true;

    /// <inheritdoc/>
    public IGesture? Press(EditorSession session, PointerInput input)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(input);
        return new LassoGesture(session, session.Viewport.ToBoard(input.Position));
    }
}
