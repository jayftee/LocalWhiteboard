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
        var selectedAsTyped = SelectedAsTyped(session, boardObjects);
        IReadOnlyList<BoardObject> selectedObjects = [.. selectedAsTyped.Where(boardObject => boardObject.Id != session.TextEdit.EditedId)];
        var crowding = LevelOfDetail.Crowding(boardObjects, visibleArea);
        var referenceId = session.Commands.ReferenceId;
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
                .Select(groupId => GroupBounds(session, groupId, selectedAsTyped))
                .OfType<Bounds>()],
            Reference = selectedObjects.FirstOrDefault(boardObject => boardObject.Id == referenceId),
            ReferenceGroupBounds = referenceId is { } groupId && session.Board.Grouping.IsGroup(groupId)
                ? GroupBounds(session, groupId, selectedAsTyped)
                : null,
            SelectionBox = session.ActiveTool == SelectTool.Instance && session.TextEdit.IsOpen == false ? SelectionBox.Of(selectedObjects) : null,
            LiveObject = session.LiveObject,
            Anchors = session.Anchors,
            Marquee = session.Marquee,
            LassoLoop = session.LassoLoop,
            Ruler = session.Ruler.IsOn ? new RulerPose(session.Ruler.Middle, session.Ruler.Angle) : null,
            EraserRing = session.ActiveTool == EraserTool.Instance ? session.Hover : null,
        };
    }

    /// <summary>The selected objects, with a text or note being edited as it is typed, not as the board still has it.</summary>
    private static IReadOnlyList<BoardObject> SelectedAsTyped(EditorSession session, IReadOnlyList<BoardObject> boardObjects) =>
        [.. boardObjects
            .Select(boardObject => boardObject.Id == session.TextEdit.EditedId ? session.TextEdit.AsTyped : boardObject)
            .OfType<BoardObject>()
            .Where(session.IsSelected)];

    private static Bounds? GroupBounds(EditorSession session, Guid groupId, IReadOnlyList<BoardObject> selectedObjects) =>
        Board.BoundsOf(selectedObjects.Where(boardObject => session.Board.Grouping.ObjectIdsIn(groupId).Contains(boardObject.Id)));
}
