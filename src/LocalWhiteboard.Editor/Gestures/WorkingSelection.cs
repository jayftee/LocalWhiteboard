using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>A working copy of the board in which the selected objects are edited, until it is committed as one undo step.</summary>
internal sealed class WorkingSelection
{
    private readonly Board _board;
    private readonly BoardObject[] _objects;
    private readonly int[] _indexes;
    private IReadOnlyList<BoardObject> _shownObjects;

    /// <summary>Initializes a new instance of the <see cref="WorkingSelection"/> class, from the board as it is now.</summary>
    /// <param name="session">The session whose selection is edited.</param>
    public WorkingSelection(EditorSession session)
    {
        _board = session.Board;
        _objects = [.. _board.Objects];
        _shownObjects = _objects;
        _indexes = [.. Enumerable.Range(0, _objects.Length).Where(index => session.IsSelected(_objects[index]))];
        Originals = [.. _indexes.Select(index => _objects[index])];
    }

    /// <summary>Gets the selected objects as they were when the gesture began, in board order.</summary>
    public IReadOnlyList<BoardObject> Originals { get; }

    /// <summary>Gets the whole board as the edit leaves it, attached ends following.</summary>
    public IReadOnlyList<BoardObject> Objects => _shownObjects;

    /// <summary>Puts edited copies in place of the selected objects.</summary>
    /// <param name="edited">The edited copies, in the same order as <see cref="Originals"/>.</param>
    public void Show(IReadOnlyList<BoardObject> edited)
    {
        for (var index = 0; index < _indexes.Length; index++)
        {
            _objects[_indexes[index]] = edited[index];
        }

        _shownObjects = Following.Apply(_objects);
    }

    /// <summary>Commits the working copy to the board as one undo step.</summary>
    public void Commit() => _board.Commit(_objects);
}
