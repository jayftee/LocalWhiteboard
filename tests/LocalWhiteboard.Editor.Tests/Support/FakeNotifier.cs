using LocalWhiteboard.Editor.Ports;

namespace LocalWhiteboard.Editor.Tests.Support;

/// <summary>A notifier that keeps every notice it was given.</summary>
internal sealed class FakeNotifier : INotifier
{
    public List<(string Message, NoticeSeverity Severity)> Notices { get; } = [];

    public void Notify(string message, NoticeSeverity severity) => Notices.Add((message, severity));
}
