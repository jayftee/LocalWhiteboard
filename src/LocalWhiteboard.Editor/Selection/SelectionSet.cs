using System.Collections;

namespace LocalWhiteboard.Editor.Selection;

/// <summary>The ids of the selected objects.</summary>
public sealed class SelectionSet : IReadOnlyCollection<Guid>
{
    private readonly HashSet<Guid> _ids = [];

    /// <summary>Gets how many objects are selected.</summary>
    public int Count => _ids.Count;

    /// <summary>Whether an object is selected.</summary>
    /// <param name="id">The object's id.</param>
    /// <returns>True when it is selected.</returns>
    public bool Contains(Guid id) => _ids.Contains(id);

    /// <summary>Selects an object.</summary>
    /// <param name="id">The object's id.</param>
    public void Add(Guid id) => _ids.Add(id);

    /// <summary>Unselects an object.</summary>
    /// <param name="id">The object's id.</param>
    public void Remove(Guid id) => _ids.Remove(id);

    /// <summary>Selects nothing.</summary>
    public void Clear() => _ids.Clear();

    /// <inheritdoc/>
    public IEnumerator<Guid> GetEnumerator() => _ids.GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Drops the ids of objects no longer on the board.</summary>
    /// <param name="presentIds">The ids of the objects on the board now.</param>
    internal void KeepOnly(IEnumerable<Guid> presentIds) => _ids.IntersectWith(presentIds);
}
