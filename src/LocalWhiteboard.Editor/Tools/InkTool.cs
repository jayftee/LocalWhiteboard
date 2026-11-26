using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Gestures;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Tools;

/// <summary>The pen, the pencil or the highlighter: dragging draws a stroke.</summary>
public sealed class InkTool : ITool
{
    private InkTool(StrokeTool kind) => Kind = kind;

    /// <summary>Gets the Pen tool.</summary>
    public static InkTool Pen { get; } = new(StrokeTool.Pen);

    /// <summary>Gets the Pencil tool.</summary>
    public static InkTool Pencil { get; } = new(StrokeTool.Pencil);

    /// <summary>Gets the Highlighter tool.</summary>
    public static InkTool Highlighter { get; } = new(StrokeTool.Highlighter);

    /// <summary>Gets which ink the tool draws with.</summary>
    public StrokeTool Kind { get; }

    /// <inheritdoc/>
    public CursorKind Cursor => CursorKind.Cross;

    /// <inheritdoc/>
    public bool ClearsSelection => true;

    /// <inheritdoc/>
    public IGesture? Press(EditorSession session, PointerInput input)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(input);
        return new DrawGesture(session, Kind, input);
    }
}
