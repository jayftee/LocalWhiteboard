using LocalWhiteboard.Domain.Transform;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Gestures;
using LocalWhiteboard.Editor.Ruling;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Session;

/// <summary>Works out the <see cref="CursorSituation"/> from the session: the tool, a held Space, the gesture and what the pointer is over.</summary>
internal static class CursorSituationBuilder
{
    /// <summary>The situation the session is in now.</summary>
    /// <param name="session">The session.</param>
    /// <param name="hover">Where the pointer was last seen over the canvas, on the screen, or null.</param>
    /// <returns>The situation.</returns>
    public static CursorSituation Of(EditorSession session, (float X, float Y)? hover)
    {
        var tool = session.SpaceHeld ? PanTool.Instance : session.ActiveTool;
        var box = session.ActiveTool == SelectTool.Instance && session.TextEdit.IsOpen == false ? SelectionBox.Of(session.SelectedObjects()) : null;
        var angle = box?.Angle ?? 0f;
        if (session.Gesture is { } gesture)
        {
            var dragged = gesture is ResizeGesture resize ? new HandleOnBox(resize.Handle, angle) : (HandleOnBox?)null;
            return new CursorSituation(tool, gesture.Drag, dragged);
        }

        if (hover is not { } screen)
        {
            return new CursorSituation(tool);
        }

        var point = session.Viewport.ToBoard(screen);
        var zoom = session.Viewport.View.Scale;
        var ruler = RulerPartAt(session, point, tool);
        if (box is not { } selectionBox)
        {
            return new CursorSituation(tool, Ruler: ruler);
        }

        var handle = selectionBox.HandleAt(point, zoom, SelectTool.HandleRadiusPixels);
        return new CursorSituation(
            tool,
            Handle: handle is { } under ? new HandleOnBox(under, angle) : null,
            Over: OverWhat(session, selectionBox, point),
            Ruler: ruler);
    }

    /// <summary>
    /// The part of the ruler a press at the point would take. The strip where an ink tool starts a straight line counts as
    /// none of it, so the tool's own cursor shows there.
    /// </summary>
    private static RulerPart RulerPartAt(EditorSession session, (float X, float Y) point, ITool tool) =>
        session.Ruler.PartAt(point, session.Viewport.View.Scale, tool) switch
        {
            RulerHit.Body => RulerPart.Body,
            RulerHit.Handle => RulerPart.RotateHandle,
            _ => RulerPart.None,
        };

    private static PointerOver OverWhat(EditorSession session, SelectionBox box, (float X, float Y) point)
    {
        var zoom = session.Viewport.View.Scale;
        var tolerance = SelectTool.HitTolerancePixels / zoom;
        var over = session.SelectedObjects().Any(selected => selected.HitTest(point, tolerance)) ? PointerOver.Selection : PointerOver.None;
        if (box.LineEndAt(point, zoom, SelectTool.HandleRadiusPixels) is not null || box.NodeAt(point, zoom, SelectTool.HandleRadiusPixels) is not null)
        {
            over |= PointerOver.EndOrNodeHandle;
        }

        return box.HitRotateHandle(point, zoom, SelectTool.HandleRadiusPixels) ? over | PointerOver.RotateHandle : over;
    }
}
