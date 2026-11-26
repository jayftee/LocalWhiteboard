namespace LocalWhiteboard.Rendering.Scenes;

/// <summary>
/// Gathers frame timings into one summary a second, for the log: how many frames were drawn, how long they took on average
/// and at worst, and what the last of them showed.
/// </summary>
public sealed class FrameSummary
{
    private const long IntervalMs = 1000;

    private double _sumMs;
    private double _slowestMs;
    private int _frames;
    private long _lastSummaryMs;

    /// <summary>Takes one frame's timing.</summary>
    /// <param name="frame">How long the frame took, and how much it drew.</param>
    /// <param name="elapsedMs">How long the app has been timing frames, in milliseconds.</param>
    /// <returns>The summary of every frame since the last one, once a second has passed since it; otherwise null.</returns>
    public FrameSummaryLine? Add(FrameTiming frame, long elapsedMs)
    {
        _sumMs += frame.Milliseconds;
        _slowestMs = Math.Max(_slowestMs, frame.Milliseconds);
        _frames++;
        if (elapsedMs - _lastSummaryMs < IntervalMs)
        {
            return null;
        }

        var line = new FrameSummaryLine(_frames, _sumMs / _frames, _slowestMs, frame);
        (_sumMs, _slowestMs, _frames, _lastSummaryMs) = (0, 0, 0, elapsedMs);
        return line;
    }
}
