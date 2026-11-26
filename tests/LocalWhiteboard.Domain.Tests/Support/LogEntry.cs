using Microsoft.Extensions.Logging;

namespace LocalWhiteboard.Domain.Tests.Support;

/// <summary>One entry a <see cref="LogRecorder"/> kept.</summary>
internal sealed record LogEntry(LogLevel Level, string Category, string Message, Exception? Exception, IReadOnlyDictionary<string, object?> Values)
{
    public object? this[string name] => Values[name];
}
