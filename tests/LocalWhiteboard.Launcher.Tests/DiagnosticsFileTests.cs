using LocalWhiteboard.Launcher.Tests.Support;
using LocalWhiteboard.Persistence;
using Serilog.Events;

namespace LocalWhiteboard.Launcher.Tests;

/// <summary>
/// The app's log, <c>diagnostics.txt</c>, is in its data folder and holds one session (ADR 0010). The launcher starts each
/// session by emptying it, but never while a copy of the app is running and writing to it. What it did is logged once the
/// log is open.
/// </summary>
public sealed class DiagnosticsFileTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "LocalWhiteboard.Launcher.Tests", Guid.NewGuid().ToString("N"));
    private readonly LogCollector _logs = new();

    public void Dispose()
    {
        _logs.Dispose();
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void The_log_is_in_the_folder_LOCAL_WHITEBOARD_DATA_names()
    {
        var file = DiagnosticsFile.For(name => name == "LOCAL_WHITEBOARD_DATA" ? @"D:\portable\data" : null, @"C:\Users\me\AppData\Local");

        Assert.Equal(@"D:\portable\data\diagnostics.txt", file.Path);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Without_LOCAL_WHITEBOARD_DATA_the_log_is_in_the_app_s_local_data_folder(string? variable)
    {
        var file = DiagnosticsFile.For(_ => variable, @"C:\Users\me\AppData\Local");

        Assert.Equal(@"C:\Users\me\AppData\Local\LocalWhiteboard\diagnostics.txt", file.Path);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(@"D:\portable\data")]
    public void The_log_is_in_the_app_s_own_data_folder(string? variable)
    {
        const string LocalAppData = @"C:\Users\me\AppData\Local";
        string? ReadVariable(string name) => name == DataFolders.OverrideVariable ? variable : null;
        var folders = new DataFolders(ReadVariable, folder => folder == Environment.SpecialFolder.LocalApplicationData ? LocalAppData : @"C:\elsewhere");

        var file = DiagnosticsFile.For(ReadVariable, LocalAppData);

        Assert.Equal(Path.Combine(folders.AutosaveFolder, "diagnostics.txt"), file.Path);
    }

    [Fact]
    public void A_new_session_empties_the_log_when_no_copy_of_the_app_is_running()
    {
        var file = LogWith("last session's lines");

        file.StartSession(aCopyIsRunning: () => false)(_logs.Log);

        Assert.Equal(string.Empty, File.ReadAllText(file.Path));
        _logs.Single(LogEventLevel.Debug, "Emptied the log for a new session");
    }

    [Fact]
    public void The_log_is_kept_while_a_copy_of_the_app_is_running_and_writing_to_it()
    {
        var file = LogWith("the running copy's lines");

        file.StartSession(aCopyIsRunning: () => true)(_logs.Log);

        Assert.Equal("the running copy's lines", File.ReadAllText(file.Path));
        _logs.Single(LogEventLevel.Debug, "Kept the log, as a copy of the app is running");
    }

    [Fact]
    public void No_log_is_made_when_there_is_none_yet()
    {
        var file = DiagnosticsFile.For(_ => _root, _root);

        file.StartSession(aCopyIsRunning: () => false)(_logs.Log);

        Assert.False(File.Exists(file.Path));
        Assert.Empty(_logs.Events);
    }

    [Fact]
    public void A_log_that_cannot_be_emptied_never_stops_the_launch()
    {
        var file = LogWith("locked");
        using var locked = new FileStream(file.Path, FileMode.Open, FileAccess.Read, FileShare.None);

        file.StartSession(aCopyIsRunning: () => false)(_logs.Log);

        Assert.IsType<IOException>(_logs.Single(LogEventLevel.Warning, "The last session's log could not be emptied").Exception);
    }

    private DiagnosticsFile LogWith(string text)
    {
        var file = DiagnosticsFile.For(_ => _root, _root);
        Directory.CreateDirectory(_root);
        File.WriteAllText(file.Path, text);
        return file;
    }
}
