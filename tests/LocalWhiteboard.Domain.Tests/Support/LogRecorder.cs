using Microsoft.Extensions.Logging;

namespace LocalWhiteboard.Domain.Tests.Support;

/// <summary>A logger factory whose loggers keep every entry, at every level, with its named values.</summary>
internal sealed class LogRecorder : ILoggerFactory
{
    private readonly Lock _lock = new();
    private readonly List<LogEntry> _entries = [];

    public IReadOnlyList<LogEntry> Entries
    {
        get
        {
            lock (_lock)
            {
                return [.. _entries];
            }
        }
    }

    /// <summary>The one entry at a level whose message starts with the given words.</summary>
    public LogEntry Single(LogLevel level, string start) =>
        Assert.Single(Entries, entry => entry.Level == level && entry.Message.StartsWith(start, StringComparison.Ordinal));

    public ILogger CreateLogger(string categoryName) => new Recorder(this, categoryName);

    public void AddProvider(ILoggerProvider provider) => throw new NotSupportedException();

    public void Dispose()
    {
    }

    private void Add(LogEntry entry)
    {
        lock (_lock)
        {
            _entries.Add(entry);
        }
    }

    private sealed class Recorder(LogRecorder recorder, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var values = state as IEnumerable<KeyValuePair<string, object?>> ?? [];
            recorder.Add(new LogEntry(logLevel, category, formatter(state, exception), exception, values.ToDictionary(pair => pair.Key, pair => pair.Value)));
        }
    }
}
