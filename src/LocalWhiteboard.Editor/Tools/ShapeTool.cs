using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Gestures;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Tools;

/// <summary>The Shape tool: dragging from corner to corner, or end to end, draws the shape kind the settings hold.</summary>
public sealed class ShapeTool : ITool
{
    private ShapeTool()
    {
    }

    /// <summary>Gets the Shape tool.</summary>
    public static ShapeTool Instance { get; } = new();

    /// <inheritdoc/>
    public CursorKind Cursor => CursorKind.Cross;

    /// <inheritdoc/>
    public bool ClearsSelection => true;

    /// <inheritdoc/>
    public IGesture? Press(EditorSession session, PointerInput input)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(input);
        return new ShapeGesture(session, input);
    }
}
