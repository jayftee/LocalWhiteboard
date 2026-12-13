using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Snapping;
using LocalWhiteboard.Domain.Transform;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Gestures;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Tools;

/// <summary>
/// The Select tool: a drag on the selection's rotation handle rotates it, one on a resize handle resizes it, one on an end
/// handle of a line or arrow moves that end, and one on a node handle of a multi-line moves that node. An Alt+click on a
/// segment of a multi-line selected alone adds a node there. Otherwise a click picks the top-most object, a drag on an object moves the selection, and a drag on empty board draws a marquee.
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

        if (input.Modifiers == Modifiers.Alt && TryPressSegment(session, point))
        {
            return null;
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
            return new LineEndGesture(session, (LineObject)session.SelectedObjects()[0], end, point);
        }

        if (box.NodeAt(point, zoom, HandleRadiusPixels) is { } node)
        {
            return new NodeGesture(session, (MultiLineObject)session.SelectedObjects()[0], node, point);
        }

        return box.HandleAt(point, zoom, HandleRadiusPixels) is { } handle ? new ResizeGesture(session, handle, point) : null;
    }

    /// <summary>
    /// Adds a node where an Alt+click falls on a segment of the multi-line that is the only thing selected; a press on one of
    /// its node handles never gets here. Snap can carry the new node onto the end of its segment, and then none is added. The
    /// board refuses a node past the limit, and says so.
    /// </summary>
    /// <returns>True when the point was on a segment, so the press is used up.</returns>
    private static bool TryPressSegment(EditorSession session, (float X, float Y) point)
    {
        if (session.SelectedObjects() is not [MultiLineObject multiLine]
            || multiLine.SegmentAt(point, HitTolerancePixels / session.Viewport.View.Scale) is not { } segment)
        {
            return false;
        }

        var place = session.SnapToGrid ? GridSnap.To(point) : point;
        var added = multiLine.WithNodeAdded(segment, place);
        if (place != multiLine.Nodes[segment - 1] && place != multiLine.Nodes[segment] && Workspace.Contains(added.Bounds))
        {
            var working = new WorkingSelection(session);
            working.Show([added]);
            working.Commit();
        }

        return true;
    }

    private static BoardObject? TopMostAt(EditorSession session, (float X, float Y) point)
    {
        var tolerance = HitTolerancePixels / session.Viewport.View.Scale;
        return session.Board.Objects.LastOrDefault(boardObject => boardObject.HitTest(point, tolerance));
    }
}
