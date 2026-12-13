using Microsoft.Extensions.Logging;

namespace LocalWhiteboard.Persistence;

/// <summary>
/// The autosave file and the previous autosave in the app's data folder. The autosave holds the board as it was last left,
/// with the file it belongs to and whether it had unsaved changes, so the next launch can carry on where this one ended.
/// Reading, backing up and discarding it never fail the app; what goes wrong is logged as a warning (ADR 0010).
/// </summary>
public sealed class AutosaveStore
{
    private readonly string _folder;
    private readonly BoardFileReader _reader;
    private readonly ILogger _log;

    /// <summary>Initializes a new instance of the <see cref="AutosaveStore"/> class.</summary>
    /// <param name="folder">The folder that holds the autosave; see <see cref="DataFolders.AutosaveFolder"/>.</param>
    /// <param name="reader">What opens the autosave.</param>
    /// <param name="log">Where the failures it drops are logged.</param>
    public AutosaveStore(string folder, BoardFileReader reader, ILogger log)
    {
        ArgumentNullException.ThrowIfNull(folder);
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(log);
        _folder = folder;
        _reader = reader;
        _log = log;
        AutosavePath = Path.Combine(folder, "autosave" + BoardFile.Extension);
        PreviousAutosavePath = Path.Combine(folder, "autosave-previous" + BoardFile.Extension);
    }

    /// <summary>Gets the autosave file.</summary>
    public string AutosavePath { get; }

    /// <summary>Gets the copy of the previous session's autosave.</summary>
    public string PreviousAutosavePath { get; }

    /// <summary>Writes the autosave atomically, creating its folder if need be.</summary>
    /// <param name="autosave">
    /// The board, with <see cref="BoardDocument.SourceFile"/> set to the file it was opened from or saved to and
    /// <see cref="BoardDocument.Unsaved"/> to whether it has changes that are not in that file.
    /// </param>
    public void Write(BoardDocument autosave)
    {
        ArgumentNullException.ThrowIfNull(autosave);
        Directory.CreateDirectory(_folder);
        AtomicFile.Write(AutosavePath, stream => BoardFileWriter.Write(stream, autosave));
    }

    /// <summary>Opens the autosave, if there is one worth carrying on with.</summary>
    /// <returns>The board, or null when there is no autosave, it cannot be read for any reason, or its board is empty and not from a newer version.</returns>
    public BoardDocument? TryRestore()
    {
        try
        {
            var autosave = File.Exists(AutosavePath) ? _reader.Read(File.ReadAllBytes(AutosavePath)) : null;
            return autosave is { Objects.Count: > 0 } or { SavedByNewerVersion: true } ? autosave : null;
        }
#pragma warning disable CA1031 // Whatever is wrong with the autosave, the app must still start, with a new board.
        catch (Exception failure)
#pragma warning restore CA1031
        {
            _log.AutosaveNotRead(AutosavePath, failure);
            return null;
        }
    }

    /// <summary>Keeps one copy of the previous session's autosave, before a file opened at startup takes its place.</summary>
    /// <returns>Whether the copy was made; false when there was no autosave or it could not be copied.</returns>
    public bool BackUp() => TryFileAction(failure => _log.AutosaveNotBackedUp(PreviousAutosavePath, failure), () =>
    {
        if (File.Exists(AutosavePath) == false)
        {
            return false;
        }

        File.Copy(AutosavePath, PreviousAutosavePath, overwrite: true);
        return true;
    });

    /// <summary>Forgets the autosave entirely, because the user chose to throw the changes away.</summary>
    /// <returns>Whether no autosave is left; false when it could not be removed.</returns>
    public bool Discard() => TryFileAction(failure => _log.AutosaveNotDiscarded(AutosavePath, failure), () =>
    {
        if (File.Exists(AutosavePath))
        {
            File.Delete(AutosavePath);
        }

        return true;
    });

    private static bool TryFileAction(Action<Exception> logFailure, Func<bool> action)
    {
        try
        {
            return action();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logFailure(ex);
            return false;
        }
    }
}
