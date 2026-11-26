using Microsoft.Extensions.Time.Testing;

namespace LocalWhiteboard.Editor.Tests.Support;

/// <summary>
/// A clock moved by hand whose new timers can be made never to fire, like the App's timers, which fire on the window's
/// thread and so cannot fire while that thread is blocked.
/// </summary>
internal sealed class HarnessClock : FakeTimeProvider
{
    /// <summary>Gets or sets a value indicating whether timers created from now on fire; those already made still do.</summary>
    public bool NewTimersFire { get; set; } = true;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
        NewTimersFire ? base.CreateTimer(callback, state, dueTime, period) : base.CreateTimer(_ => { }, null, dueTime, period);
}
