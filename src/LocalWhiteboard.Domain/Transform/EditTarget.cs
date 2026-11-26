using LocalWhiteboard.Domain.Objects;

namespace LocalWhiteboard.Domain.Transform;

/// <summary>Which text or note a click or double-click would edit.</summary>
public static class EditTarget
{
    /// <summary>
    /// The text or note under the point, or null. Only the top-most object there counts: a text hidden under a shape is not
    /// the one being clicked on, so a click on the shape does not reach through to it.
    /// </summary>
    /// <param name="objects">The board's objects, bottom first.</param>
    /// <param name="point">The point on the board.</param>
    /// <param name="tolerance">How far off an object the point may be and still count.</param>
    /// <returns>The text or note to edit, or null.</returns>
    public static BoardObject? At(IReadOnlyList<BoardObject> objects, (float X, float Y) point, float tolerance)
    {
        var top = objects.LastOrDefault(boardObject => boardObject.HitTest(point, tolerance));
        return top is TextObject or NoteObject ? top : null;
    }
}
