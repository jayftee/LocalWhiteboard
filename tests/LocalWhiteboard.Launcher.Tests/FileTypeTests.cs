using LocalWhiteboard.Launcher.Tests.Support;
using Serilog.Events;

namespace LocalWhiteboard.Launcher.Tests;

/// <summary>
/// Registering the file type is logged at Debug with how many entries it changed. A registration that fails is logged as a
/// warning and never stops the launch (ADR 0010).
/// </summary>
public sealed class FileTypeTests : IDisposable
{
    private readonly LogCollector _logs = new();

    public void Dispose() => _logs.Dispose();

    [Fact]
    public void Registering_logs_how_many_entries_changed_at_Debug()
    {
        FileType.Register(_logs.Log, () => 2);

        var registered = _logs.Single(LogEventLevel.Debug, "Registered the \".localwhiteboard\" file type");
        Assert.Equal(2, LogCollector.Value(registered, "Changed"));
        Assert.Equal("LocalWhiteboard.Launcher.FileType", LogCollector.Value(registered, "SourceContext"));
    }

    [Fact]
    public void A_registration_that_fails_is_logged_as_a_warning_with_its_exception_and_the_launch_goes_on()
    {
        var failure = new UnauthorizedAccessException("locked down");

        FileType.Register(_logs.Log, () => throw failure);

        var warning = _logs.Single(LogEventLevel.Warning, "The \".localwhiteboard\" file type could not be registered");
        Assert.Same(failure, warning.Exception);
    }
}
