using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Transform;
using LocalWhiteboard.Editor.Ruling;
using LocalWhiteboard.Editor.Tools;
using LocalWhiteboard.Editor.Viewing;

namespace LocalWhiteboard.Editor.Session;

/// <summary>Takes the scene, what one frame draws, from the session.</summary>
internal static class SceneBuilder
{
    /// <summary>The scene the session shows now.</summary>
    /// <param name="session">The session.</param>
    /// <returns>The scene.</returns>
    public static Scene Of(EditorSession session)
    {
        var boardObjects = session.Gesture?.ShownObjects ?? session.Board.Objects;
        var viewport = session.Viewport;
        var visibleArea = viewport.VisibleArea;
        IReadOnlyList<BoardObject> selectedObjects = [.. boardObjects.Where(session.IsSelected)];
        var crowding = LevelOfDetail.Crowding(boardObjects, visibleArea);
        var referenceId = session.Selection.Count > 1 ? session.Selection.ReferenceId : null;
        return new Scene
        {
            View = viewport.View,
            VisibleArea = visibleArea,
            Look = session.Look,
            Objects = [.. session.ShownObjects.Where(boardObject => boardObject.Bounds.Intersects(visibleArea))],
            ShownCount = boardObjects.Count,
            Detail = viewport.IsMoving ? LevelOfDetail.WhileMoving(crowding) : LevelOfDetail.WhileStill(crowding),
            SelectedObjects = selectedObjects,
            SelectedGroupBounds = [.. session.Selection
                .Where(session.Board.Grouping.IsGroup)
                .Select(groupId => Board.BoundsOf(selectedObjects.Where(boardObject => session.Board.Grouping.ObjectIdsIn(groupId).Contains(boardObject.Id))))
                .OfType<Bounds>()],
            Reference = selectedObjects.FirstOrDefault(boardObject => boardObject.Id == referenceId),
            ReferenceGroupBounds = referenceId is { } groupId && session.Board.Grouping.IsGroup(groupId)
                ? Board.BoundsOf(selectedObjects.Where(boardObject => session.Board.Grouping.ObjectIdsIn(groupId).Contains(boardObject.Id)))
                : null,
            SelectionBox = session.ActiveTool == SelectTool.Instance && session.TextEdit.IsOpen == false ? SelectionBox.Of(selectedObjects) : null,
            LiveObject = session.LiveObject,
            Anchors = session.Gesture?.Anchors,
            Marquee = session.Marquee,
            LassoLoop = session.LassoLoop,
            Ruler = session.Ruler.IsOn ? new RulerPose(session.Ruler.Middle, session.Ruler.Angle) : null,
            EraserRing = session.ActiveTool == EraserTool.Instance ? session.Hover : null,
        };
    }
}
