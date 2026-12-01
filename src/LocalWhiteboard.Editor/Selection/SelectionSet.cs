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

    /// <summary>Drops the ids of objects no longer on the board, keeping the order of the rest.</summary>
    /// <param name="presentIds">The ids of the objects on the board now.</param>
    internal void KeepOnly(IEnumerable<Guid> presentIds)
    {
        _ids.IntersectWith(presentIds);
        _pickedIds.RemoveAll(id => _ids.Contains(id) == false);
    }
}
