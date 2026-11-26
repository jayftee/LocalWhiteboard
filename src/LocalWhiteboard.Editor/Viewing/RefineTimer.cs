namespace LocalWhiteboard.Editor.Viewing;

/// <summary>
/// Asks for one full-detail redraw <see cref="LevelOfDetail.RefineAfter"/> after the view last changed, on a board big enough
/// to have been drawn coarse while it moved.
/// </summary>
public sealed class RefineTimer : IDisposable
{
    private readonly TimeProvider _clock;
    private ITimer? _timer;

    /// <summary>Initializes a new instance of the <see cref="RefineTimer"/> class.</summary>
    /// <param name="clock">The time source the wait is measured on; its timers decide which thread <see cref="Due"/> is raised on.</param>
    public RefineTimer(TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        _clock = clock;
    }

    /// <summary>Raised when the view has been still long enough to be redrawn in full detail.</summary>
    public event EventHandler? Due;

    /// <summary>Starts the wait again after a change to the view, unless the board is too small ever to be drawn coarse.</summary>
    /// <param name="objectCount">How many objects the board has.</param>
    public void ViewChanged(int objectCount)
    {
        if (LevelOfDetail.CanBeCoarse(objectCount))
        {
            _timer ??= _clock.CreateTimer(_ => Due?.Invoke(this, EventArgs.Empty), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            _timer.Change(LevelOfDetail.RefineAfter, Timeout.InfiniteTimeSpan);
        }
    }

    /// <summary>Stops any refine still waiting.</summary>
    public void Dispose() => _timer?.Dispose();
}
