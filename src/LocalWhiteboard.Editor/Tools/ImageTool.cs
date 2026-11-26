using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Gestures;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Tools;

/// <summary>The Image tool: a click lets the person pick pictures, which are added centred on the click.</summary>
public sealed class ImageTool : ITool
{
    private ImageTool()
    {
    }

    /// <summary>Gets the Image tool.</summary>
    public static ImageTool Instance { get; } = new();

    /// <inheritdoc/>
    public CursorKind Cursor => CursorKind.Cross;

    /// <inheritdoc/>
    public bool ClearsSelection => true;

    /// <inheritdoc/>
    public IGesture? Press(EditorSession session, PointerInput input)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(input);
        return new PlaceGesture(session, input, point => _ = session.Pictures.PickAsync(point));
    }
}
