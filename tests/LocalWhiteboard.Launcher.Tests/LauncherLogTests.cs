using System.Text.RegularExpressions;

namespace LocalWhiteboard.Launcher.Tests;

/// <summary>
/// The launcher writes to the app's log as the app does (ADR 0010): in the same line format, adding to the file with shared
/// writes, warnings and errors always, and its debug lines only with <c>LOCAL_WHITEBOARD_DIAG=1</c>.
/// </summary>
public sealed partial class LauncherLogTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "LocalWhiteboard.Launcher.Tests", Guid.NewGuid().ToString("N"));

    private string LogPath => Path.Combine(_root, "diagnostics.txt");

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void A_line_has_the_time_the_level_the_source_and_the_message_as_the_app_writes_them()
    {
        using (var log = LauncherLog.Open(LogPath, DiagnosticsOn))
        {
            log.ForContext(typeof(Installer)).Debug("Unpacked this build into {Folder}", @"C:\app\0123");
        }

        Assert.Matches(AppLine(), File.ReadAllText(LogPath));
    }

    [Fact]
    public void Without_LOCAL_WHITEBOARD_DIAG_only_warnings_and_errors_are_written_with_their_exceptions()
    {
        using (var log = LauncherLog.Open(LogPath, _ => null))
        {
            log.Debug("a step");
            log.Warning(new IOException("locked"), "a failure carried on from");
            log.Error("a failure that stopped the start");
        }

        var text = File.ReadAllText(LogPath);
        Assert.DoesNotContain("a step", text, StringComparison.Ordinal);
        Assert.Contains("[WRN] : a failure carried on from" + Environment.NewLine + "System.IO.IOException: locked", text, StringComparison.Ordinal);
        Assert.Contains("[ERR] : a failure that stopped the start", text, StringComparison.Ordinal);
    }

    [Fact]
    public void The_launcher_adds_to_what_is_already_in_the_log()
    {
        Directory.CreateDirectory(_root);
        File.WriteAllText(LogPath, "the app's line" + Environment.NewLine);

        using (var log = LauncherLog.Open(LogPath, DiagnosticsOn))
        {
            log.Debug("the launcher's line");
        }

        var lines = File.ReadAllLines(LogPath);
        Assert.Equal("the app's line", lines[0]);
        Assert.EndsWith("the launcher's line", lines[1], StringComparison.Ordinal);
    }

    [Fact]
    public void The_log_is_written_while_the_app_has_it_open_with_shared_writes()
    {
        Directory.CreateDirectory(_root);
        using var app = new FileStream(LogPath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);

        using (var log = LauncherLog.Open(LogPath, DiagnosticsOn))
        {
            log.Debug("the launcher's line");
        }

        using var reader = new StreamReader(new FileStream(LogPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
        Assert.Contains("the launcher's line", reader.ReadToEnd(), StringComparison.Ordinal);
    }

    [Fact]
    public void A_log_that_cannot_be_opened_never_stops_the_launch()
    {
        Directory.CreateDirectory(LogPath);

        using var log = LauncherLog.Open(LogPath, DiagnosticsOn);
        log.Error("nowhere to go");
    }

    private static string? DiagnosticsOn(string name) => name == "LOCAL_WHITEBOARD_DIAG" ? "1" : null;

    [GeneratedRegex(@"^\d{4}-\d\d-\d\d \d\d:\d\d:\d\d\.\d{3} \[DBG\] LocalWhiteboard\.Launcher\.Installer: Unpacked this build into C:\\app\\0123\r\n$")]
    private static partial Regex AppLine();
}
