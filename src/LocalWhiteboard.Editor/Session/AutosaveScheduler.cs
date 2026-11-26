using LocalWhiteboard.Persistence;
using Microsoft.Extensions.Logging;

namespace LocalWhiteboard.Editor.Session;

/// <summary>
/// Writes the autosave 900 ms after the last change, one write at a time on the worker. A write that fails is dropped
/// without a word to the person, as the autosave is a safety net that must never interrupt them, and logged as a warning;
/// only the last one, as the window closes, says why it failed. Once the person chooses to throw their changes away,
/// nothing more is written.
/// </summary>
internal sealed class AutosaveScheduler : IDisposable
{
    private static readonly TimeSpan _delay = TimeSpan.FromMilliseconds(900);
    private static readonly TimeSpan _longestWait = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan _waitSlice = TimeSpan.FromMilliseconds(20);

    private readonly AutosaveStore _store;
    private readonly Func<BoardDocument> _capture;
    private readonly TimeProvider _clock;
    private readonly TaskScheduler _worker;
    private readonly ITimer _timer;
    private readonly ILogger _log;
    private Task _writes = Task.CompletedTask;
    private bool _stopped;

    /// <summary>Initializes a new instance of the <see cref="AutosaveScheduler"/> class.</summary>
    /// <param name="store">Where the autosave is written.</param>
    /// <param name="capture">Takes the board as it is now, to be written.</param>
    /// <param name="clock">The clock that times the wait after the last change.</param>
    /// <param name="worker">Where the writes run.</param>
    /// <param name="log">Where each write's size and time, and the failures dropped, are logged.</param>
    public AutosaveScheduler(AutosaveStore store, Func<BoardDocument> capture, TimeProvider clock, TaskScheduler worker, ILogger log)
    {
        _log = log;
        _store = store;
        _capture = capture;
        _clock = clock;
        _worker = worker;
        _timer = clock.CreateTimer(_ => WriteNow(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    /// <summary>Something changed: the autosave is written 900 ms from now, unless something else changes first.</summary>
    public void Schedule()
    {
        if (_stopped == false)
        {
            _ = _timer.Change(_delay, Timeout.InfiniteTimeSpan);
        }
    }

    /// <summary>Takes the board now and writes it after the writes already waiting.</summary>
    public void WriteNow()
    {
        StopTimer();
        if (_stopped)
        {
            return;
        }

        _ = QueueWriteAsync(TryWrite);
    }

    /// <summary>
    /// The last autosave, as the window closes. It goes on the worker after the writes already waiting, like every other
    /// autosave, so it never writes at the same time as an earlier one and an earlier one can never overwrite it. This thread
    /// waits up to 10 s for it, reading the clock rather than waiting for a timer, as the App's timers fire on this thread.
    /// </summary>
    /// <returns>
    /// Null when the last autosave was written, or nothing was to be written; otherwise why it was not written in time.
    /// </returns>
    public string? WriteBeforeExit()
    {
        StopTimer();
        return _stopped ? null : WaitForLastWrite(QueueWriteAsync(WriteAndLog));
    }

    /// <summary>
    /// Forgets the autosave and writes no more. It first waits up to 10 s for a write already running, which would otherwise
    /// bring the autosave back.
    /// </summary>
    /// <returns>A task that completes when the autosave has been removed, or could not be.</returns>
    public async Task DiscardAsync()
    {
        _stopped = true;
        StopTimer();
        _ = await WritesFinishInTimeAsync();
        _ = _store.Discard();
    }

    /// <summary>Stops the wait for the next write.</summary>
    public void Dispose() => _timer.Dispose();

    private async Task<bool> WritesFinishInTimeAsync()
    {
        try
        {
#pragma warning disable VSTHRD003 // The writes run on the worker and never need this thread, so waiting for them cannot deadlock.
            await _writes.WaitAsync(_longestWait, _clock);
#pragma warning restore VSTHRD003
            return true;
        }
        catch (TimeoutException failure)
        {
            _log.DiscardedWithoutWaiting(_longestWait.TotalSeconds, failure);
            return false;
        }
    }

    private Task QueueWriteAsync(Action<BoardDocument> write)
    {
        var autosave = _capture();
        _writes = _writes.ContinueWith(_ => write(autosave), CancellationToken.None, TaskContinuationOptions.None, _worker);
        return _writes;
    }

    private string? WaitForLastWrite(Task lastWrite)
    {
        var started = _clock.GetTimestamp();
#pragma warning disable VSTHRD002 // The window is closing and must not go before the last autosave is written. The writes run on the worker, never on this thread, so they cannot deadlock.
        while (Task.WaitAny([lastWrite], _waitSlice) < 0)
#pragma warning restore VSTHRD002
        {
            if (_clock.GetElapsedTime(started) >= _longestWait)
            {
                return $"they were not written within {_longestWait.TotalSeconds:0} seconds.";
            }
        }

        return lastWrite.Exception?.InnerException?.Message;
    }

    private void StopTimer() => _timer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);

    private void WriteAndLog(BoardDocument autosave)
    {
        var started = _clock.GetTimestamp();
        _store.Write(autosave);
        var milliseconds = _clock.GetElapsedTime(started).TotalMilliseconds;
        var bytes = new FileInfo(_store.AutosavePath).Length;
        _log.Autosaved(bytes, milliseconds);
    }

    private void TryWrite(BoardDocument autosave)
    {
        try
        {
            WriteAndLog(autosave);
        }
#pragma warning disable CA1031 // The autosave is a safety net: a failed write is dropped rather than interrupting the person.
        catch (Exception failure)
#pragma warning restore CA1031
        {
            _log.AutosaveNotWritten(failure);
        }
    }
}
