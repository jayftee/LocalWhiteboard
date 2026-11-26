using Serilog;

namespace LocalWhiteboard.Launcher;

/// <summary>
/// The app's log, <c>diagnostics.txt</c> in its data folder, which holds one session (ADR 0010). The launcher starts each
/// session by emptying it, unless a copy of the app is still running and writing to it; after that, the launcher and the
/// app only add to it.
/// </summary>
internal sealed class DiagnosticsFile
{
    private const string DataFolderVariable = "LOCAL_WHITEBOARD_DATA";
    private const string FileName = "diagnostics.txt";

    private DiagnosticsFile(string path) => Path = path;

    /// <summary>Gets the log's full path.</summary>
    public string Path { get; }

    /// <summary>
    /// The log in the app's data folder: the folder <c>LOCAL_WHITEBOARD_DATA</c> names, else <c>LocalWhiteboard</c> in the
    /// local application data folder, as the app's own data folders have it.
    /// </summary>
    /// <param name="readVariable">Reads an environment variable, or gives null when it is not set.</param>
    /// <param name="localAppData">The person's local application data folder.</param>
    /// <returns>The log.</returns>
    public static DiagnosticsFile For(Func<string, string?> readVariable, string localAppData)
    {
        var folder = readVariable(DataFolderVariable) is { Length: > 0 } custom ? custom : System.IO.Path.Combine(localAppData, "LocalWhiteboard");
        return new DiagnosticsFile(System.IO.Path.Combine(folder, FileName));
    }

    /// <summary>
    /// Starts a new session's log by emptying the last one, unless a copy of the app is running, which would lose what it is
    /// writing. A log that is missing is not made, and one that cannot be emptied is left as it is. The log is not open yet,
    /// so what happened is handed back, to be logged once it is: at Debug, or at Warning when the log could not be emptied.
    /// </summary>
    /// <param name="aCopyIsRunning">Whether any copy of the app is running now.</param>
    /// <returns>Writes what happened to the log, once it is open.</returns>
    public Action<ILogger> StartSession(Func<bool> aCopyIsRunning)
    {
        if (aCopyIsRunning())
        {
            return log => log.Debug("Kept the log, as a copy of the app is running and may be writing to it");
        }

        if (File.Exists(Path) == false)
        {
            return _ => { };
        }

        try
        {
            File.WriteAllText(Path, string.Empty);
            return log => log.Debug("Emptied the log for a new session");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return log => log.Warning(ex, "The last session's log could not be emptied, so this session adds to it");
        }
    }
}
