using System.Collections;

namespace LocalWhiteboard.Editor.Selection;

/// <summary>The ids of the selected objects, in the order they were picked. The first is the reference.</summary>
public sealed class SelectionSet : IReadOnlyCollection<Guid>
{
    private readonly List<Guid> _pickedIds = [];
    private readonly HashSet<Guid> _ids = [];

    /// <summary>Gets how many objects are selected.</summary>
    public int Count => _pickedIds.Count;

    /// <summary>Gets the reference: the first object picked, or null when nothing is selected.</summary>
    public Guid? ReferenceId => _pickedIds.Count > 0 ? _pickedIds[0] : null;

    /// <summary>Whether an object is selected.</summary>
    /// <param name="id">The object's id.</param>
    /// <returns>True when it is selected.</returns>
    public bool Contains(Guid id) => _ids.Contains(id);

    /// <summary>Selects an object, after those already selected. Does nothing when it is already selected.</summary>
    /// <param name="id">The object's id.</param>
    public void Add(Guid id)
    {
        if (_ids.Add(id))
        {
            _pickedIds.Add(id);
        }
    }

    /// <summary>Unselects an object.</summary>
    /// <param name="id">The object's id.</param>
    public void Remove(Guid id)
    {
        if (_ids.Remove(id))
        {
            _pickedIds.Remove(id);
        }
    }

    /// <summary>Selects nothing.</summary>
    public void Clear()
    {
        _ids.Clear();
        _pickedIds.Clear();
    }

    /// <inheritdoc/>
    public IEnumerator<Guid> GetEnumerator() => _pickedIds.GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>
    /// Keeps the selection right after the board changed: each id becomes its outermost group's, or is dropped when it is no
    /// longer on the board. The order is kept, and a group reached twice stays at its first place.
    /// </summary>
    /// <param name="outermostOf">The outermost group's id for an id, the id itself, or null when it is gone from the board.</param>
    internal void Retarget(Func<Guid, Guid?> outermostOf) => ReplaceWith([.. _pickedIds.Select(outermostOf).OfType<Guid>()]);

    /// <summary>Selects these and nothing else, in this order; an id given twice stays at its first place.</summary>
    /// <param name="ids">The ids of the objects and groups to select.</param>
    internal void ReplaceWith(IEnumerable<Guid> ids)
    {
        List<Guid> pickedIds = [.. ids];
        Clear();
        foreach (var id in pickedIds)
        {
            Add(id);
        }
    }
}
