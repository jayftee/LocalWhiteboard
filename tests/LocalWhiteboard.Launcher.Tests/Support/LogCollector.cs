using System.Globalization;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace LocalWhiteboard.Launcher.Tests.Support;

/// <summary>A Serilog logger that keeps every event, at every level.</summary>
internal sealed class LogCollector : IDisposable
{
    private readonly Sink _sink = new();
    private readonly Logger _logger;

    public LogCollector() => _logger = new LoggerConfiguration().MinimumLevel.Verbose().WriteTo.Sink(_sink).CreateLogger();

    public ILogger Log => _logger;

    public IReadOnlyList<LogEvent> Events => _sink.Events;

    /// <summary>The message as it reads in the log; text values are in quotes.</summary>
    public static string Message(LogEvent logEvent) => logEvent.RenderMessage(CultureInfo.InvariantCulture);

    /// <summary>A named value of the event.</summary>
    public static object? Value(LogEvent logEvent, string name) => ((ScalarValue)logEvent.Properties[name]).Value;

    /// <summary>The one event at a level whose message starts with the given words.</summary>
    public LogEvent Single(LogEventLevel level, string start) =>
        Assert.Single(Events, logEvent => logEvent.Level == level && Message(logEvent).StartsWith(start, StringComparison.Ordinal));

    public void Dispose() => _logger.Dispose();

    private sealed class Sink : ILogEventSink
    {
        private readonly Lock _lock = new();
        private readonly List<LogEvent> _events = [];

        public IReadOnlyList<LogEvent> Events
        {
            get
            {
                lock (_lock)
                {
                    return [.. _events];
                }
            }
        }

        public void Emit(LogEvent logEvent)
        {
            lock (_lock)
            {
                _events.Add(logEvent);
            }
        }
    }
}
