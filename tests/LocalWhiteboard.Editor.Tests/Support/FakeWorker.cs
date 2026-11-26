namespace LocalWhiteboard.Editor.Tests.Support;

/// <summary>
/// A worker that runs work at once, on the thread that hands it over, or, while it is held, keeps the work waiting until the
/// test runs it.
/// </summary>
internal sealed class FakeWorker : TaskScheduler
{
    private readonly Lock _lock = new();
    private readonly List<Task> _waitingTasks = [];

    public bool IsHolding { get; set; }

    public int WaitingCount
    {
        get
        {
            lock (_lock)
            {
                return _waitingTasks.Count;
            }
        }
    }

    /// <summary>Runs the waiting work, oldest first, including any work it hands over in turn.</summary>
    public void RunWaiting()
    {
        while (TryTakeOldest(out var task))
        {
            _ = TryExecuteTask(task);
        }
    }

    protected override void QueueTask(Task task)
    {
        if (IsHolding)
        {
            lock (_lock)
            {
                _waitingTasks.Add(task);
            }
        }
        else
        {
            _ = TryExecuteTask(task);
        }
    }

#pragma warning disable CC0041 // The signature is TaskScheduler's.
    protected override bool TryExecuteTaskInline(Task task, bool taskWasPreviouslyQueued) => IsHolding == false && TryExecuteTask(task);
#pragma warning restore CC0041

    protected override IEnumerable<Task> GetScheduledTasks()
    {
        lock (_lock)
        {
            return [.. _waitingTasks];
        }
    }

    private bool TryTakeOldest(out Task task)
    {
        lock (_lock)
        {
            task = _waitingTasks.FirstOrDefault()!;
            _waitingTasks.Remove(task);
            return task is not null;
        }
    }
}
