using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Transform;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Selection;

/// <summary>
/// The commands that act on the selection. The key map and the actions-panel buttons both call these, and each one that
/// changes the board is one undo step.
/// </summary>
public sealed class SelectionCommands
{
    private const float CopyOffset = 24f;

    private const string PastTheEdge = "That would put something past the edge of the workspace.";

    private const string AtTheEdge = "That is the edge of the workspace.";

    private const string NudgeRun = "nudge";

    private readonly EditorSession _session;

    /// <summary>Initializes a new instance of the <see cref="SelectionCommands"/> class.</summary>
    /// <param name="session">The session the commands act on.</param>
    internal SelectionCommands(EditorSession session) => _session = session;

    /// <summary>Gets a value indicating whether there is something to rotate: not a line or multi-line on its own.</summary>
    internal bool CanRotate => SelectionBox.Of(_session.SelectedObjects()) is { CanRotate: true };

    /// <summary>Gets a value indicating whether there is something to group: two or more objects or groups selected.</summary>
    internal bool CanGroup => Selection.Count > 1;

    /// <summary>Gets a value indicating whether there is something to ungroup: a selected group.</summary>
    internal bool CanUngroup => Selection.Any(Board.Grouping.IsGroup);

    /// <summary>Gets a value indicating whether an align has something to line the selection up with.</summary>
    internal bool CanAlign => PlanAlign() is not null;

    /// <summary>Gets a value indicating whether there is something to distribute: three or more that Align would count.</summary>
    internal bool CanDistribute => Selection.Count > 2 && AlignableIds().Count > 2;

    /// <summary>
    /// Gets what the others would line up with: the first picked of those Align counts, when it counts more than one. An
    /// attached line is not counted, so it is never the reference.
    /// </summary>
    internal Guid? ReferenceId => Selection.Count > 1 && AlignableIds() is [var first, _, ..] ? first : null;

    private SelectionSet Selection => _session.Selection;

    private Board Board => _session.Board;

    /// <summary>Removes the selected objects.</summary>
    public void Delete()
    {
        if (Selection.Count > 0)
        {
            Board.Commit([.. Unselected()]);
        }
    }

    /// <summary>
    /// Lines the selection up by one edge or middle of its bounds, as one undo step: with several objects or groups selected,
    /// every one but the reference lines up with the reference; with one, it lines up with the box around everything else but
    /// the lines attached to it. An attached line, or a group of nothing else, is not counted: it follows its objects
    /// instead. Snap does not apply. Refused with a notice when anything would reach past the workspace edge.
    /// </summary>
    /// <param name="edge">Which edge or middle lines up.</param>
    public void Align(AlignEdge edge)
    {
        if (PlanAlign() is not var (target, movingPicks))
        {
            return;
        }

        MovePicks(movingPicks, [.. movingPicks.Select(pickObjects => Alignment.ShiftFor(BoundsOfPick(pickObjects), target, edge))]);
    }

    /// <summary>
    /// Spaces three or more selected objects and groups, counted as for <see cref="Align"/>, along one direction so the gaps
    /// between their bounds are equal, as one undo step. The two at the ends stay, and neither the pick order nor the stacking order changes anything. Snap does
    /// not apply. Refused with a notice when anything would reach past the workspace edge.
    /// </summary>
    /// <param name="direction">The direction to space them along.</param>
    public void Distribute(DistributeDirection direction)
    {
        if (CanDistribute is false)
        {
            return;
        }

        List<IReadOnlyList<BoardObject>> picks = [.. InStackingOrder(AlignableIds()).Select(ObjectsOf)];
        MovePicks(picks, Distribution.ShiftsFor([.. picks.Select(BoundsOfPick)], direction));
    }

    /// <summary>
    /// Ctrl+Shift+G: joins the selected objects and groups into one group, which becomes the only thing selected, as one undo
    /// step. Nothing happens with fewer than two selected. The stacking order does not change.
    /// </summary>
    public void Group()
    {
        if (CanGroup is false)
        {
            return;
        }

        var group = new Group(Guid.NewGuid(), InStackingOrder(Selection));
        Board.Commit(Board.Objects, Board.Grouping.With(group));
        Selection.ReplaceWith([group.Id]);
        _session.SelectionChanged();
    }

    /// <summary>
    /// Ctrl+Shift+U: takes every selected group apart by one level, as one undo step. Its members stay selected in its place,
    /// in stacking order. The stacking order does not change.
    /// </summary>
    public void Ungroup()
    {
        var grouping = Board.Grouping;
        if (CanUngroup is false)
        {
            return;
        }

        List<Guid> groupIds = [.. Selection.Where(grouping.IsGroup)];
        List<Guid> selectedIds = [.. Selection.SelectMany(id => groupIds.Contains(id) ? InStackingOrder(grouping.MembersOf(id)) : [id])];
        var ungrouped = grouping;
        foreach (var groupId in groupIds)
        {
            ungrouped = ungrouped.Ungrouped(groupId);
        }

        Board.Commit(Board.Objects, ungrouped);
        Selection.ReplaceWith(selectedIds);
        _session.SelectionChanged();
    }

    /// <summary>Copies the selection 24 units down and right, and selects the copies.</summary>
    public void Duplicate() => AddAndSelect(OffsetCopies(Copies.Of(_session.SelectedObjects(), Board.Grouping)));

    /// <summary>Puts the selection on top of everything else, keeping its own order.</summary>
    public void BringToFront()
    {
        if (Selection.Count > 0)
        {
            Board.Commit([.. Unselected(), .. _session.SelectedObjects()]);
        }
    }

    /// <summary>Puts the selection under everything else, keeping its own order.</summary>
    public void SendToBack()
    {
        if (Selection.Count > 0)
        {
            Board.Commit([.. _session.SelectedObjects(), .. Unselected()]);
        }
    }

    /// <summary>Moves each selected object up past the nearest object above it that is not selected.</summary>
    public void BringForward() => StepThrough(Enumerable.Range(0, Math.Max(Board.Objects.Count - 1, 0)).Reverse(), 1);

    /// <summary>Moves each selected object down past the nearest object below it that is not selected.</summary>
    public void SendBackward() => StepThrough(Enumerable.Range(1, Math.Max(Board.Objects.Count - 1, 0)), -1);

    /// <summary>
    /// Moves the selection by an amount, unless that would put any of it past the workspace edge, which an informational notice
    /// says. A run of nudges is one undo step.
    /// </summary>
    /// <param name="across">How far right to move, in board units.</param>
    /// <param name="down">How far down to move, in board units.</param>
    public void Nudge(float across, float down)
    {
        var shift = Affine.Translate(across, down);
        var movedObjects = Following.DetachedFromTheRest(_session.SelectedObjects()).Select(boardObject => boardObject.Transformed(shift)).ToList();
        if (InsideWorkspaceOrSay(movedObjects, AtTheEdge, NoticeSeverity.Attention))
        {
            ReplaceSelected(movedObjects, NudgeRun);
        }
    }

    /// <summary>Rotates the selection a quarter anticlockwise about the middle of its box (the Turn left button).</summary>
    public void RotateLeft() => RotateSelection(-MathF.PI / 2);

    /// <summary>Rotates the selection a quarter clockwise about the middle of its box (the Turn right button).</summary>
    public void RotateRight() => RotateSelection(MathF.PI / 2);

    /// <summary>Rotates the selection by 15° anticlockwise about the middle of its box (Ctrl+Shift+Left).</summary>
    public void RotateStepLeft() => RotateSelection(-SelectionRotation.SnapStep);

    /// <summary>Rotates the selection by 15° clockwise about the middle of its box (Ctrl+Shift+Right).</summary>
    public void RotateStepRight() => RotateSelection(SelectionRotation.SnapStep);

    /// <summary>
    /// Ctrl+Up: stands each selected object upright about the middle of its own frame, and points each line and arrow right,
    /// an attached end staying on its anchor. A line attached at both ends is left. Nothing is committed when every one
    /// already is, and nothing changes when any would reach past the workspace edge.
    /// </summary>
    public void SetAngleToZero()
    {
        if (CanRotate is false)
        {
            return;
        }

        var uprightObjects = StoodUpright();
        if (InsideWorkspaceOrSay(uprightObjects, PastTheEdge, NoticeSeverity.Warning))
        {
            ReplaceSelected(uprightObjects);
        }
    }

    /// <summary>Switches to the Select tool and selects everything on the board.</summary>
    public void SelectAll()
    {
        _session.SetTool(SelectTool.Instance);
        SelectOnly(Board.Objects);
    }

    /// <summary>Selects nothing.</summary>
    public void ClearSelection() => SelectOnly([]);

    /// <summary>New copies, with new ids, 24 units down and right: how a duplicate or a paste lands.</summary>
    /// <param name="originals">The objects and groups to copy.</param>
    /// <returns>The copies.</returns>
    internal static Copies OffsetCopies(Copies originals) => originals.Renewed(Affine.Translate(CopyOffset, CopyOffset));

    /// <summary>
    /// Puts new objects on top of the board and selects only them. Nothing changes when any would reach past the workspace edge,
    /// which a notice says, or when the board is full, which the board's own notice says.
    /// </summary>
    /// <param name="addedObjects">The new objects.</param>
    /// <returns>True when they were added.</returns>
    internal bool AddAndSelect(IReadOnlyList<BoardObject> addedObjects) => AddAndSelect(new Copies(addedObjects, []));

    /// <summary>Puts new objects on top of the board, with the new groups joining them, and selects only them, as the other does.</summary>
    /// <param name="added">The new objects and groups.</param>
    /// <returns>True when they were added.</returns>
    internal bool AddAndSelect(Copies added)
    {
        var addedObjects = added.Objects;
        if (addedObjects.Count == 0 || InsideWorkspaceOrSay(addedObjects, PastTheEdge, NoticeSeverity.Warning) is false)
        {
            return false;
        }

        _session.Drawing.Finish();
        if (Board.Commit([.. Board.Objects, .. addedObjects], added.Groups.Aggregate(Board.Grouping, (grouping, group) => grouping.With(group))))
        {
            SelectOnly(addedObjects);
            return true;
        }

        return false;
    }

    /// <summary>Puts changed copies of the selected objects in their places, as one undo step or as part of a run.</summary>
    /// <param name="changedObjects">The changed copies, which keep their ids.</param>
    /// <param name="coalesceKey">The kind of change, to coalesce a run of them into one step, or null.</param>
    internal void ReplaceSelected(IReadOnlyList<BoardObject> changedObjects, string? coalesceKey = null)
    {
        if (changedObjects.Count > 0)
        {
            Board.Commit(With(changedObjects), coalesceKey);
        }
    }

    private static bool IsAttachedToAny(LinkObject link, HashSet<Guid> objectIds) =>
        (link.From is { } from && objectIds.Contains(from.ObjectId)) || (link.To is { } to && objectIds.Contains(to.ObjectId));

    /// <summary>The board's objects with these in the places of the ones that share their ids.</summary>
    private IReadOnlyList<BoardObject> With(IReadOnlyList<BoardObject> changedObjects)
    {
        var changedById = changedObjects.ToDictionary(boardObject => boardObject.Id);
        return [.. Board.Objects.Select(boardObject => changedById.GetValueOrDefault(boardObject.Id, boardObject))];
    }

    private void SelectOnly(IEnumerable<BoardObject> boardObjects)
    {
        Selection.Clear();
        foreach (var boardObject in boardObjects)
        {
            Selection.Add(_session.OutermostIdOf(boardObject.Id));
        }

        _session.SelectionChanged();
    }

    /// <summary>Whether every object lies inside the workspace; when not, the person is told.</summary>
    private bool InsideWorkspaceOrSay(IReadOnlyList<BoardObject> boardObjects, string notice, NoticeSeverity severity)
    {
        var inside = SelectionRotation.AllInsideWorkspace(boardObjects);
        if (inside is false)
        {
            _session.Notifier.Notify(notice, severity);
        }

        return inside;
    }

    /// <summary>
    /// Moves each pick's objects by its shift, as one undo step. Nothing is committed when none moves, and nothing moves when
    /// any would reach past the workspace edge.
    /// </summary>
    private void MovePicks(IReadOnlyList<IReadOnlyList<BoardObject>> picks, IReadOnlyList<(float X, float Y)> shifts)
    {
        List<BoardObject> movedObjects = [];
        foreach (var (pickObjects, (across, down)) in picks.Zip(shifts))
        {
            if (across != 0f || down != 0f)
            {
                movedObjects.AddRange(pickObjects.Select(boardObject => boardObject.Transformed(Affine.Translate(across, down))));
            }
        }

        if (movedObjects.Count > 0 && InsideWorkspaceOrSay(movedObjects, PastTheEdge, NoticeSeverity.Warning))
        {
            ReplaceSelected(movedObjects);
        }
    }

    private Bounds BoundsOfPick(IReadOnlyList<BoardObject> pickObjects) => Board.BoundsOf(pickObjects).GetValueOrDefault();

    private void RotateSelection(float radians)
    {
        if (CanRotate is false)
        {
            return;
        }

        var rotatedObjects = SelectionRotation.Rotate(_session.SelectedObjects(), radians);
        if (InsideWorkspaceOrSay(rotatedObjects, PastTheEdge, NoticeSeverity.Warning))
        {
            ReplaceSelected(rotatedObjects);
        }
    }

    /// <summary>What Align and Distribute count, in pick order: every selected object or group but one that is all attached lines.</summary>
    private List<Guid> AlignableIds()
    {
        var grouping = Board.Grouping;
        var attachedIds = Board.Objects.OfType<LinkObject>().Where(link => link.IsAttached).Select(link => link.Id).ToHashSet();
        return [.. Selection.Where(id => grouping.ObjectIdsIn(id).All(attachedIds.Contains) is false)];
    }

    /// <summary>
    /// What an align lines up with, and the objects of each pick that moves (a selected object, or a selected group with all
    /// its objects): null when there is nothing to line up with.
    /// </summary>
    private (Bounds Target, IReadOnlyList<IReadOnlyList<BoardObject>> MovingPicks)? PlanAlign()
    {
        var alignableIds = AlignableIds();
        if (alignableIds is [var referenceId, _, ..])
        {
            return Board.BoundsOf(ObjectsOf(referenceId)) is { } target ? (target, [.. alignableIds.Skip(1).Select(ObjectsOf)]) : null;
        }

        if (alignableIds is not [var onlyId])
        {
            return null;
        }

        var onlyObjects = ObjectsOf(onlyId);
        return Board.BoundsOf(AllBut(onlyObjects)) is { } around ? (around, [onlyObjects]) : null;
    }

    /// <summary>The board without these objects and the lines attached to them, which would move when they do.</summary>
    private IEnumerable<BoardObject> AllBut(IReadOnlyList<BoardObject> movingObjects)
    {
        var movingIds = movingObjects.Select(boardObject => boardObject.Id).ToHashSet();
        return Board.Objects.Except(movingObjects).Where(boardObject => boardObject is not LinkObject link || IsAttachedToAny(link, movingIds) is false);
    }

    private IReadOnlyList<BoardObject> ObjectsOf(Guid pickedId) => ObjectsIn(Board.Grouping.ObjectIdsIn(pickedId));

    /// <summary>
    /// The selected objects that Ctrl+Up changes, as it leaves them. The lines are pointed after the rest stand, from where
    /// their anchors are by then.
    /// </summary>
    private List<BoardObject> StoodUpright()
    {
        List<BoardObject> stoodObjects = [.. _session.SelectedObjects()
            .Where(boardObject => boardObject is not LineObject && SelectionRotation.Direction(boardObject) != 0f)
            .Select(boardObject => boardObject.Upright())];
        var pointedLines = Following.Apply(With(stoodObjects)).OfType<LineObject>()
            .Where(line => _session.IsSelected(line) && line.IsAttachedAtBothEnds is false && SelectionRotation.Direction(line) != 0f)
            .Select(line => line.Upright());
        return [.. stoodObjects, .. pointedLines];
    }

    private IReadOnlyList<BoardObject> ObjectsIn(IReadOnlyList<Guid> objectIds) => [.. Board.Objects.Where(boardObject => objectIds.Contains(boardObject.Id))];

    /// <summary>Objects and groups in stacking order: each where its backmost object is.</summary>
    private List<Guid> InStackingOrder(IEnumerable<Guid> pickedIds)
    {
        var grouping = Board.Grouping;
        var indexesById = Board.Objects.Select((boardObject, index) => (boardObject.Id, index)).ToDictionary();
        return [.. pickedIds.OrderBy(pickedId => grouping.ObjectIdsIn(pickedId).Min(objectId => indexesById[objectId]))];
    }

    private IEnumerable<BoardObject> Unselected() => Board.Objects.Except(_session.SelectedObjects());

    /// <summary>Swaps each selected object with its neighbour on one side when that neighbour is not selected, visiting from that side.</summary>
    private void StepThrough(IEnumerable<int> indexes, int side)
    {
        var objects = Board.Objects.ToList();
        var anySwapped = false;
        foreach (var index in indexes)
        {
            if (_session.IsSelected(objects[index]) && _session.IsSelected(objects[index + side]) is false)
            {
                (objects[index], objects[index + side]) = (objects[index + side], objects[index]);
                anySwapped = true;
            }
        }

        if (anySwapped)
        {
            Board.Commit(objects);
        }
    }
}
