using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Snapping;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Gestures;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Tools;

/// <summary>
/// The Text tool: a click places a new text at the size slider's text size, its top-left on the grid when snap is on. A click
/// on a text or note already there edits it instead.
/// </summary>
public sealed class TextTool : ITool
{
    private TextTool()
    {
    }

    /// <summary>Gets the Text tool.</summary>
    public static TextTool Instance { get; } = new();

    /// <inheritdoc/>
    public CursorKind Cursor => CursorKind.IBeam;

    /// <inheritdoc/>
    public bool ClearsSelection => true;

    /// <inheritdoc/>
    public IGesture? Press(EditorSession session, PointerInput input)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(input);
        return new PlaceGesture(session, input, point => session.TextEdit.EditOrPlace(point, at => NewText(session, string.Empty, at)));
    }

    /// <summary>
    /// Makes a new text as the Text tool does: in the ink colour, at the size slider's text size and in the style for new
    /// text, its top-left at the point, or on the grid when snap is on.
    /// </summary>
    /// <param name="session">The session whose settings and snap the text follows.</param>
    /// <param name="text">The text's words.</param>
    /// <param name="point">The top-left corner on the board, before snapping.</param>
    /// <returns>The new text, not yet on the board.</returns>
    internal static TextObject NewText(EditorSession session, string text, (float X, float Y) point)
    {
        var (x, y) = session.SnapToGrid ? GridSnap.To(point) : point;
        var settings = session.Settings;
        var appearance = new TextAppearance(settings.InkColor, StrokeStyle.TextSize(settings.Width), settings.NewTextStyle);
        return new TextObject(new TextBlock(text, x, y), appearance, session.TextMeasurer);
    }
}
