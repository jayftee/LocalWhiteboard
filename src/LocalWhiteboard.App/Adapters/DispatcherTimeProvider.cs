using Microsoft.UI.Dispatching;

namespace LocalWhiteboard.App.Adapters;

/// <summary>
/// The system clock, with timers that fire on the window's thread, so that what the session does when a timer fires (the
/// autosave's snapshot, the full-detail redraw, the focus grace) happens where the board lives (ADR 0008).
/// </summary>
/// <param name="queue">The window's dispatcher queue.</param>
internal sealed class DispatcherTimeProvider(DispatcherQueue queue) : TimeProvider
{
    /// <inheritdoc/>
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new QueueTimer(queue.CreateTimer(), () => callback(state));
        timer.Change(dueTime, period);
        return timer;
    }

    /// <summary>A dispatcher-queue timer behind the <see cref="ITimer"/> shape: a first wait, then an optional repeat.</summary>
    private sealed class QueueTimer : ITimer
    {
        private readonly DispatcherQueueTimer _timer;
        private TimeSpan _period = Timeout.InfiniteTimeSpan;

        public QueueTimer(DispatcherQueueTimer timer, Action fire)
        {
            _timer = timer;
            _timer.Tick += (_, _) =>
            {
                Repeat();
                fire();
            };
        }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            _timer.Stop();
            _period = period;
            if (dueTime != Timeout.InfiniteTimeSpan)
            {
                _timer.Interval = dueTime;
                _timer.IsRepeating = false;
                _timer.Start();
            }

            return true;
        }

        public void Dispose() => _timer.Stop();

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }

        private void Repeat()
        {
            if (_period != Timeout.InfiniteTimeSpan)
            {
                _timer.Interval = _period;
                _timer.Start();
            }
        }
    }
}
