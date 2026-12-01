using LocalWhiteboard.Domain.Objects;

namespace LocalWhiteboard.Domain.Document;

/// <summary>The snapshots undo and redo step between, each with what it costs against the limits.</summary>
internal sealed class History
{
    private const int MaxSteps = 200;

    private readonly List<Step> _steps = [new Step([], Grouping.None, default)];
    private int _index;
    private string? _lastCoalesceKey;

    /// <summary>Gets the step the board shows now.</summary>
    public Step Current => _steps[_index];

    /// <summary>Gets a value indicating whether there is a step before the current one.</summary>
    public bool CanUndo => _index > 0;

    /// <summary>Gets a value indicating whether there is a step after the current one.</summary>
    public bool CanRedo => _index < _steps.Count - 1;

    /// <summary>Makes the step current: in place of the current one when it continues a run under one key, or else after it.</summary>
    /// <param name="step">The new step.</param>
    /// <param name="coalesceKey">The kind of change, or null.</param>
    public void Record(Step step, string? coalesceKey)
    {
        if (coalesceKey is not null && coalesceKey == _lastCoalesceKey && _index > 0)
        {
            _steps[_index] = step;
        }
        else
        {
            _steps.RemoveRange(_index + 1, _steps.Count - _index - 1);
            _steps.Add(step);
            if (_steps.Count > MaxSteps)
            {
                _steps.RemoveAt(0);
            }

            _index = _steps.Count - 1;
        }

        _lastCoalesceKey = coalesceKey;
    }

    /// <summary>Makes the step before current. The caller checks <see cref="CanUndo"/>.</summary>
    public void Undo()
    {
        _index--;
        _lastCoalesceKey = null;
    }

    /// <summary>Makes the step after current. The caller checks <see cref="CanRedo"/>.</summary>
    public void Redo()
    {
        _index++;
        _lastCoalesceKey = null;
    }

    /// <summary>Forgets every step and starts again from one.</summary>
    /// <param name="step">The only step.</param>
    public void Restart(Step step)
    {
        _steps.Clear();
        _steps.Add(step);
        _index = 0;
        _lastCoalesceKey = null;
    }

    /// <summary>Drops the steps, other than the current one, that can no longer be shown.</summary>
    /// <param name="drops">Whether a step is to be dropped.</param>
    /// <returns>True when a step was dropped.</returns>
    public bool DropOthersWhere(Func<Step, bool> drops)
    {
        var current = Current;
        var removedCount = _steps.RemoveAll(step => step != current && drops(step));
        _index = _steps.IndexOf(current);
        _lastCoalesceKey = null;
        return removedCount > 0;
    }

    /// <summary>One snapshot and its cost. Each step is its own entry, even when two hold the same objects.</summary>
    /// <param name="objects">The objects.</param>
    /// <param name="grouping">The groups joining them.</param>
    /// <param name="usage">What they cost against the limits.</param>
    internal sealed class Step(IReadOnlyList<BoardObject> objects, Grouping grouping, BoardUsage usage)
    {
        /// <summary>Gets the objects.</summary>
        public IReadOnlyList<BoardObject> Objects { get; } = objects;

        /// <summary>Gets the groups joining the objects.</summary>
        public Grouping Grouping { get; } = grouping;

        /// <summary>Gets what the objects cost against the limits.</summary>
        public BoardUsage Usage { get; } = usage;
    }
}
