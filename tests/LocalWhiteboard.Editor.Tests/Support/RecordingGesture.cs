using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Gestures;
using LocalWhiteboard.Editor.Input;

namespace LocalWhiteboard.Editor.Tests.Support;

/// <summary>A gesture that notes every move, release and cancel.</summary>
internal sealed class RecordingGesture : IGesture
{
    public List<PointerInput> Moves { get; } = [];

    public List<PointerInput> Releases { get; } = [];

    public int Cancels { get; private set; }

    public CursorDrag Drag => CursorDrag.Marquee;

    public BoardObject? LiveObject => null;

    public IReadOnlyList<BoardObject>? ShownObjects => null;

    public void Move(PointerInput input) => Moves.Add(input);

    public void Release(PointerInput input) => Releases.Add(input);

    public void Cancel() => Cancels++;
}
