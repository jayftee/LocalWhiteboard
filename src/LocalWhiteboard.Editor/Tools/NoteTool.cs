using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Snapping;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Gestures;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Tools;

/// <summary>
/// The Note tool: a click places a new 180 × 180 note centred on it, its top-left corner on the grid when snap is on. A click
/// on a text or note already there edits it instead.
/// </summary>
public sealed class NoteTool : ITool
{
    /// <summary>The width and height of a new note.</summary>
    public const float NewNoteSide = 180f;

    private NoteTool()
    {
    }

    /// <summary>Gets the Note tool.</summary>
    public static NoteTool Instance { get; } = new();

    /// <inheritdoc/>
    public CursorKind Cursor => CursorKind.Cross;

    /// <inheritdoc/>
    public bool ClearsSelection => true;

    /// <inheritdoc/>
    public IGesture? Press(EditorSession session, PointerInput input)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(input);
        return new PlaceGesture(session, input, point => session.TextEdit.EditOrPlace(point, at => NewNote(session, at)));
    }

    private static NoteObject NewNote(EditorSession session, (float X, float Y) point)
    {
        var corner = (point.X - (NewNoteSide / 2), point.Y - (NewNoteSide / 2));
        var (x, y) = session.SnapToGrid ? GridSnap.To(corner) : corner;
        var settings = session.Settings;
        return new NoteObject(string.Empty, new Bounds(x, y, NewNoteSide, NewNoteSide), new NoteAppearance(settings.NoteColor, Style: settings.NewTextStyle));
    }
}
