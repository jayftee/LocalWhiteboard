using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Viewing;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>One press-drag-release on the board. It holds its own drag state, and commits once, on release.</summary>
public interface IGesture
{
    /// <summary>Gets what the gesture is doing, which decides the cursor while it lasts.</summary>
    CursorDrag Drag { get; }

    /// <summary>Gets the object being made, shown on top of the board until the release adds it, or null.</summary>
    BoardObject? LiveObject { get; }

    /// <summary>Gets the objects as the gesture would leave them, shown in place of the board's until the release commits them, or null.</summary>
    IReadOnlyList<BoardObject>? ShownObjects { get; }

    /// <summary>
    /// Gets a value indicating whether Escape drops the gesture: true for the gestures that pick or change the selection, which
    /// leave the board as it was; ink, shapes, the eraser, panning and the ruler carry on.
    /// </summary>
    bool EscapeCancels => false;

    /// <summary>Gets the anchors to show while the gesture places a start or end, or null.</summary>
    AnchorMarks? Anchors => null;

    /// <summary>Follows the pointer.</summary>
    /// <param name="input">The pointer move.</param>
    void Move(PointerInput input);

    /// <summary>Finishes the gesture.</summary>
    /// <param name="input">The pointer release.</param>
    void Release(PointerInput input);

    /// <summary>Drops the gesture, leaving the board as it was.</summary>
    void Cancel();
}
