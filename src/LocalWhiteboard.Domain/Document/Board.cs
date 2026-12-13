using System.Globalization;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;

namespace LocalWhiteboard.Domain.Document;

/// <summary>
/// The board: the current snapshot of objects, its undo and redo history, and the pictures' assets. Every commit stores a
/// new snapshot of immutable objects, so undo only moves back through the history.
/// </summary>
public sealed class Board
{
    private readonly History _history = new();
    private readonly AssetStore _assets = new();

    /// <summary>Raised after a commit, undo, redo or reset, and when releasing pictures drops history steps.</summary>
    public event EventHandler? Changed;

    /// <summary>Raised when a change was refused because the board is full, with why in plain words.</summary>
    public event EventHandler<LimitReachedEventArgs>? LimitReached;

    /// <summary>Gets the objects on the board now.</summary>
    public IReadOnlyList<BoardObject> Objects => _history.Current.Objects;

    /// <summary>Gets the groups joining the objects.</summary>
    public Grouping Grouping => _history.Current.Grouping;

    /// <summary>Gets how much of the object and point limits the board uses now.</summary>
    public BoardUsage Usage => _history.Current.Usage;

    /// <summary>Gets a value indicating whether there is a step to undo.</summary>
    public bool CanUndo => _history.CanUndo;

    /// <summary>Gets a value indicating whether there is a step to redo.</summary>
    public bool CanRedo => _history.CanRedo;

    /// <summary>
    /// Gets the pictures' encoded bytes by asset id. A picture removed from the board is kept, so that undoing the removal can
    /// bring it back, until a new picture needs its room (see <see cref="AddAsset"/>).
    /// </summary>
    public IReadOnlyDictionary<string, byte[]> Assets => _assets.All;

    /// <summary>Gets the encoded size of every picture held, including removed ones that undo could still bring back.</summary>
    public long AssetBytes => _assets.TotalBytes;

    /// <summary>Gets the encoded size of the pictures on the board now. Only these count against the limit.</summary>
    public long PictureBytesOnBoard => _assets.BytesOf(AssetIdsOnBoard());

    /// <summary>The smallest upright box around all the objects.</summary>
    /// <param name="objects">The objects.</param>
    /// <returns>The box, or null when there are no objects.</returns>
    public static Bounds? BoundsOf(IEnumerable<BoardObject> objects)
    {
        ArgumentNullException.ThrowIfNull(objects);
        Bounds? total = null;
        foreach (var boardObject in objects)
        {
            total = total is null ? boardObject.Bounds : Bounds.Union(total.Value, boardObject.Bounds);
        }

        return total;
    }

    /// <summary>
    /// Records the objects as the new snapshot, unless that would grow the board past a limit: then nothing changes and
    /// <see cref="LimitReached"/> says why. Removing things is always allowed. Consecutive commits under the same key (a
    /// slider drag, arrow-key nudging) replace one history step instead of adding a step each. Attached ends follow their
    /// objects as part of the same change.
    /// </summary>
    /// <param name="next">The objects the board is to hold.</param>
    /// <param name="coalesceKey">The kind of change, to coalesce a run of them into one step, or null.</param>
    /// <returns>True when the change was recorded.</returns>
    public bool Commit(IReadOnlyList<BoardObject> next, string? coalesceKey = null)
    {
        ArgumentNullException.ThrowIfNull(next);
        return Record(next, Grouping.PrunedTo(next.Select(boardObject => boardObject.Id).ToHashSet()), coalesceKey);
    }

    /// <summary>
    /// Records the objects and the groups joining them as the new snapshot, refusing growth past a limit and coalescing as the
    /// commit of objects alone does. Unlike that commit, which keeps the groups of the objects that stay, it takes the groups
    /// as given, and checks them.
    /// </summary>
    /// <param name="next">The objects the board is to hold.</param>
    /// <param name="grouping">The groups joining them.</param>
    /// <param name="coalesceKey">The kind of change, to coalesce a run of them into one step, or null.</param>
    /// <returns>True when the change was recorded.</returns>
    /// <exception cref="ArgumentException">The groups break one of the rules every grouping keeps.</exception>
    public bool Commit(IReadOnlyList<BoardObject> next, Grouping grouping, string? coalesceKey = null)
    {
        ArgumentNullException.ThrowIfNull(next);
        ArgumentNullException.ThrowIfNull(grouping);
        grouping.Check(next);
        return Record(next, grouping, coalesceKey);
    }

    /// <summary>Adds one object on top of the others.</summary>
    /// <param name="boardObject">The object.</param>
    /// <returns>True when it was added.</returns>
    public bool Add(BoardObject boardObject) => Commit([.. Objects, boardObject]);

    /// <summary>Replaces the whole board (New, Open) and forgets all history.</summary>
    /// <param name="objects">The objects, which the board copies.</param>
    /// <param name="assets">The pictures' bytes by asset id.</param>
    public void Reset(IReadOnlyList<BoardObject> objects, IReadOnlyDictionary<string, byte[]> assets) => Reset(objects, Grouping.None, assets);

    /// <summary>Replaces the whole board (Open, restoring the autosave), with the groups joining its objects, and forgets all history.</summary>
    /// <param name="objects">The objects, which the board copies.</param>
    /// <param name="grouping">The groups joining them.</param>
    /// <param name="assets">The pictures' bytes by asset id.</param>
    /// <exception cref="ArgumentException">The groups break one of the rules every grouping keeps.</exception>
    public void Reset(IReadOnlyList<BoardObject> objects, Grouping grouping, IReadOnlyDictionary<string, byte[]> assets)
    {
        ArgumentNullException.ThrowIfNull(grouping);
        ArgumentNullException.ThrowIfNull(assets);
        BoardObject[] ownObjects = [.. objects];
        grouping.Check(ownObjects);
        _assets.Replace(assets);
        _history.Restart(new History.Step(ownObjects, grouping, BoardUsage.Of(ownObjects)));
        RaiseChanged();
    }

    /// <summary>Steps back one snapshot, if there is one.</summary>
    public void Undo()
    {
        if (CanUndo)
        {
            _history.Undo();
            RaiseChanged();
        }
    }

    /// <summary>Steps forward one snapshot, if there is one.</summary>
    public void Redo()
    {
        if (CanRedo)
        {
            _history.Redo();
            RaiseChanged();
        }
    }

    /// <summary>The smallest upright box around everything on the board.</summary>
    /// <returns>The box, or null when the board is empty.</returns>
    public Bounds? ContentBounds() => BoundsOf(Objects);

    /// <summary>
    /// Why the picture cannot be put on the board, in plain words, or null when it can. A picture already on the board costs
    /// nothing more, and pictures removed from the board do not count: their room is given back when needed.
    /// </summary>
    /// <param name="bytes">The encoded picture.</param>
    /// <returns>Why not, or null.</returns>
    public string? PictureRefusal(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        return _assets.Refusal(bytes, AssetIdsOnBoard());
    }

    /// <summary>
    /// Stores the bytes and returns their id; identical pictures share one entry. When the pictures held, including those
    /// removed from the board, would pass the limit, the removed ones are let go first, and so are the undo and redo steps
    /// that showed them, since those steps can no longer be restored.
    /// </summary>
    /// <param name="bytes">The encoded picture.</param>
    /// <returns>Its asset id.</returns>
    public string AddAsset(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        if (_assets.NeedsRoomFor(bytes))
        {
            ReleaseRemovedPictures();
        }

        return _assets.Add(bytes);
    }

    private static string? GrowthRefusal(BoardUsage current, BoardUsage next)
    {
        if (next.Objects > current.Objects && next.Objects > BoardLimits.MaxObjects)
        {
            return string.Format(
                CultureInfo.CurrentCulture,
                "This board is full: it already has {0:N0} pieces, which is the most it can hold ({1:N0}). Delete something or start a new board.",
                current.Objects,
                BoardLimits.MaxObjects);
        }

        if (next.Points > current.Points && next.Points > BoardLimits.MaxPoints)
        {
            return string.Format(
                CultureInfo.CurrentCulture,
                "This board is full: its pen strokes are as detailed as it can hold ({0:N0} points). Delete something or start a new board.",
                BoardLimits.MaxPoints);
        }

        if (next.SurplusNodes > current.SurplusNodes)
        {
            return string.Format(
                CultureInfo.CurrentCulture,
                "This line has as many nodes as it can hold ({0:N0} between its ends).",
                BoardLimits.MaxNodesBetweenEnds);
        }

        return null;
    }

    private static HashSet<string> AssetIdsIn(IReadOnlyList<BoardObject> objects) => [.. objects.OfType<PictureObject>().Select(picture => picture.AssetId)];

    private bool Record(IReadOnlyList<BoardObject> next, Grouping grouping, string? coalesceKey)
    {
        next = Following.Apply(next);
        var usage = BoardUsage.Of(next);
        var refusal = GrowthRefusal(Usage, usage);
        if (refusal is not null)
        {
            LimitReached?.Invoke(this, new LimitReachedEventArgs(refusal));
            return false;
        }

        _history.Record(new History.Step(next, grouping, usage), coalesceKey);
        RaiseChanged();
        return true;
    }

    private HashSet<string> AssetIdsOnBoard() => AssetIdsIn(Objects);

    private void ReleaseRemovedPictures()
    {
        var removedIds = _assets.IdsOtherThan(AssetIdsOnBoard());
        if (removedIds.Count == 0)
        {
            return;
        }

        var anyStepDropped = _history.DropOthersWhere(step => AssetIdsIn(step.Objects).Overlaps(removedIds));
        _assets.Release(removedIds);
        if (anyStepDropped)
        {
            RaiseChanged();
        }
    }

    private void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
