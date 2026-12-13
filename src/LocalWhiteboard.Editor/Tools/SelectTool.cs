using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Transform;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Gestures;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Tools;

/// <summary>
/// The Select tool: a drag on the selection's rotation handle rotates it, one on a resize handle resizes it, and one on an
/// end handle of a line or arrow moves that end. Otherwise a click picks the top-most object, a drag on an object moves the selection, and a drag on empty board draws a marquee.
/// With Shift or Ctrl, a click adds the object, or takes it out when it is already selected. A drag with Ctrl copies the
/// selection.
/// </summary>
public sealed class SelectTool : ITool
{
    /// <summary>How near an object a press or the pointer still counts as on it, in screen pixels.</summary>
    internal const float HitTolerancePixels = 6f;

    /// <summary>How near a handle a press or the pointer still counts as on it, in screen pixels.</summary>
    internal const float HandleRadiusPixels = 11f;

    private SelectTool()
    {
    }

    /// <summary>Gets the Select tool.</summary>
    public static SelectTool Instance { get; } = new();

    /// <inheritdoc/>
    public CursorKind Cursor => CursorKind.Arrow;

    /// <inheritdoc/>
    public bool Picks => true;

    /// <inheritdoc/>
    public IGesture? Press(EditorSession session, PointerInput input)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(input);
        var point = session.Viewport.ToBoard(input.Position);
        var addsOrTakesOut = input.AddsToSelection;
        if (HandleGesture(session, point) is { } transform)
        {
            return transform;
        }

        var selection = session.Selection;
        if (TopMostAt(session, point) is not { } hit)
        {
            if (addsOrTakesOut == false)
            {
                selection.Clear();
                session.SelectionChanged();
            }

            return new MarqueeGesture(session, point);
        }

        var pickedId = session.OutermostIdOf(hit.Id);
        Guid? takenOutUnlessMoved = addsOrTakesOut && selection.Contains(pickedId) ? pickedId : null;
        if (addsOrTakesOut == false && selection.Contains(pickedId) == false)
        {
            selection.Clear();
        }

        selection.Add(pickedId);
        session.SelectionChanged();
        return input.Modifiers.HasFlag(Modifiers.Control)
            ? new CopyDragGesture(session, point, takenOutUnlessMoved)
            : new MoveGesture(session, point, takenOutUnlessMoved);
    }

    private static IGesture? HandleGesture(EditorSession session, (float X, float Y) point)
    {
        if (SelectionBox.Of(session.SelectedObjects()) is not { } box)
        {
            return null;
        }

        var zoom = session.Viewport.View.Scale;
        if (box.HitRotateHandle(point, zoom, HandleRadiusPixels))
        {
            return new RotateGesture(session, box, point);
        }

        if (box.LineEndAt(point, zoom, HandleRadiusPixels) is { } end)
        {
            return new LineEndGesture(session, end, point);
        }

        return box.HandleAt(point, zoom, HandleRadiusPixels) is { } handle ? new ResizeGesture(session, handle, point) : null;
    }

    private static BoardObject? TopMostAt(EditorSession session, (float X, float Y) point)
    {
        var tolerance = HitTolerancePixels / session.Viewport.View.Scale;
        return session.Board.Objects.LastOrDefault(boardObject => boardObject.HitTest(point, tolerance));
    }
}
