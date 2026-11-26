using System.Diagnostics;
using System.Globalization;
using LocalWhiteboard.Rendering.Scenes;
using Microsoft.Extensions.Logging;

namespace LocalWhiteboard.App.Platform;

/// <summary>Logs a summary of the frames drawn, about once a second, at Trace, for measuring how the app copes with big boards.</summary>
internal sealed class FrameLog
{
    private const long BytesPerMegabyte = 1024 * 1024;

    private readonly ILogger _log;
    private readonly FrameSummary _summary = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    private FrameLog(ILogger log) => _log = log;

    /// <summary>What takes each frame's timing: nothing when the log leaves out Trace lines, so frames are not timed at all.</summary>
    /// <param name="log">The log.</param>
    /// <returns>The frame recorder, or null.</returns>
    public static Action<FrameTiming>? WhenLogged(ILogger log) => log.IsEnabled(LogLevel.Trace) ? new FrameLog(log).Record : null;

    private void Record(FrameTiming frame)
    {
        if (_summary.Add(frame, _clock.ElapsedMilliseconds) is not { } line)
        {
            return;
        }

        using var process = Process.GetCurrentProcess();
        var memory = string.Create(CultureInfo.InvariantCulture, $"{GC.GetTotalMemory(false) / BytesPerMegabyte} MB managed, {process.WorkingSet64 / BytesPerMegabyte} MB in all");
        var last = line.Last;
        _log.Frames(line.Frames, line.AverageMs, line.SlowestMs, last.Drawn, last.Total, last.Zoom, memory);
    }
}
