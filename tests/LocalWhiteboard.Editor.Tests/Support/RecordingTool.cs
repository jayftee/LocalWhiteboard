using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Gestures;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Support;

/// <summary>A tool that notes every press, and starts a gesture that notes what reaches it.</summary>
internal sealed class RecordingTool(bool clearsSelection = true, bool startsGesture = true) : ITool
{
    public List<PointerInput> Presses { get; } = [];

    public RecordingGesture? Gesture { get; private set; }

    public CursorKind Cursor => CursorKind.Cross;

    public bool ClearsSelection => clearsSelection;

    public IGesture? Press(EditorSession session, PointerInput input)
    {
        Presses.Add(input);
        Gesture = startsGesture ? new RecordingGesture() : null;
        return Gesture;
    }
}
