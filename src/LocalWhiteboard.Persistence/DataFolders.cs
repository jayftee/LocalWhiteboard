using Microsoft.Extensions.Logging;

namespace LocalWhiteboard.Persistence;

/// <summary>
/// Where the app keeps its own data, and where it suggests boards go. The autosave lives in
/// <c>%LOCALAPPDATA%\LocalWhiteboard</c>, unless the <c>LOCAL_WHITEBOARD_DATA</c> environment variable names another folder
/// (for a portable setup, or for testing without touching real work). Boards go to <c>Documents\My Whiteboards</c>,
/// which is created the first time it is needed, not before.
/// </summary>
public sealed class DataFolders
{
    /// <summary>The environment variable that moves the app's own data to another folder.</summary>
    public const string OverrideVariable = "LOCAL_WHITEBOARD_DATA";

    /// <summary>The name of the folder in Documents where boards are suggested to go.</summary>
    public const string BoardsFolderName = "My Whiteboards";

    private const string AppFolderName = "LocalWhiteboard";

    /// <summary>Initializes a new instance of the <see cref="DataFolders"/> class.</summary>
    /// <param name="readVariable">Reads an environment variable, or gives null when it is not set.</param>
    /// <param name="specialFolder">Gives the path of a special folder of the user's.</param>
    public DataFolders(Func<string, string?> readVariable, Func<Environment.SpecialFolder, string> specialFolder)
    {
        ArgumentNullException.ThrowIfNull(readVariable);
        ArgumentNullException.ThrowIfNull(specialFolder);
        AutosaveFolder = readVariable(OverrideVariable) is { Length: > 0 } custom
            ? custom
            : Path.Combine(specialFolder(Environment.SpecialFolder.LocalApplicationData), AppFolderName);
        DocumentsFolder = specialFolder(Environment.SpecialFolder.MyDocuments);
        MyWhiteboardsFolder = Path.Combine(DocumentsFolder, BoardsFolderName);
    }

    /// <summary>Gets the folder that holds the autosave and the previous autosave.</summary>
    public string AutosaveFolder { get; }

    /// <summary>Gets the user's Documents folder.</summary>
    public string DocumentsFolder { get; }

    /// <summary>Gets <c>Documents\My Whiteboards</c>, which may not exist yet.</summary>
    public string MyWhiteboardsFolder { get; }

    /// <summary>The folders of the user running the app, read from the real environment.</summary>
    /// <returns>The folders.</returns>
    public static DataFolders ForThisUser() => new(Environment.GetEnvironmentVariable, Environment.GetFolderPath);

    /// <summary>Creates <c>My Whiteboards</c> if need be, as the place to save into.</summary>
    /// <param name="log">Where falling back to Documents is logged, as a warning.</param>
    /// <returns>My Whiteboards, or Documents itself when My Whiteboards cannot be created.</returns>
    public string EnsureMyWhiteboardsFolder(ILogger log)
    {
        ArgumentNullException.ThrowIfNull(log);
        try
        {
            return Directory.CreateDirectory(MyWhiteboardsFolder).FullName;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log.MyWhiteboardsNotCreated(MyWhiteboardsFolder, DocumentsFolder, ex);
            return DocumentsFolder;
        }
    }
}
