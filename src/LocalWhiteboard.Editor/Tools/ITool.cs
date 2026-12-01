using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Gestures;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Tools;

/// <summary>What a press on the board does right now. Each tool is one class, and a press starts a gesture.</summary>
public interface ITool
{
    /// <summary>Gets the cursor to show over the board while nothing is being dragged.</summary>
    CursorKind Cursor { get; }

    /// <summary>
    /// Gets a value indicating whether the tool picks objects. Switching to a tool that picks keeps the selection, and while
    /// it is active the panels show the selection and act on it; switching to any other tool clears the selection.
    /// </summary>
    bool Picks { get; }

    /// <summary>Starts a gesture from a press.</summary>
    /// <param name="session">The session the press happened in.</param>
    /// <param name="input">The press.</param>
    /// <returns>The gesture that follows the pointer until it comes up, or null when the press does nothing more.</returns>
    IGesture? Press(EditorSession session, PointerInput input);
}
