using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Editor.Pictures;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Persistence;
using Microsoft.Extensions.Logging;

namespace LocalWhiteboard.Editor.Session;

/// <summary>
/// The board as a file: which file it is, whether it has unsaved changes, and the flows that start, open, save, export and
/// close it, with the autosave kept a moment after every change. Each flow first commits any text still being typed and ends any line being drawn.
/// </summary>
public sealed class DocumentSession : IDisposable
{
    private const string UntitledName = "Untitled";
    private const string DefaultFileName = "board";
    private const float LargestExportSide = 8000f;
    private const string OpenFailure = "Could not open that file";
    private const string UnsavedMessage = "The current board has changes that are not saved to a file.";
    private const string NewerVersionWarning = "This board was saved by a newer version of Local Whiteboard. Saving it may lose content.";

    private readonly EditorSession _session;
    private readonly IDialogs _dialogs;
    private readonly IFileDialogs _fileDialogs;
    private readonly IPictureRenderer _renderer;
    private readonly TaskScheduler _worker;
    private readonly DataFolders _folders;
    private readonly BoardFileReader _reader;
    private readonly AutosaveStore _store;
    private readonly AutosaveScheduler _autosave;
    private readonly TimeProvider _clock;
    private readonly ILogger _log;
    private bool _closeConfirmed;
    private bool _savedByNewerVersion;

    /// <summary>Initializes a new instance of the <see cref="DocumentSession"/> class.</summary>
    /// <param name="session">The session whose board this is.</param>
    /// <param name="ports">The dialogs, pickers, renderer, worker, folders and clock.</param>
    internal DocumentSession(EditorSession session, EditorPorts ports)
    {
        _session = session;
        _dialogs = ports.Dialogs;
        _fileDialogs = ports.FileDialogs;
        _renderer = ports.PictureRenderer;
        _worker = ports.Worker;
        _folders = ports.Folders;
        _clock = ports.Clock;
        _log = ports.Logs.CreateLogger<DocumentSession>();
        _reader = new BoardFileReader(ports.TextMeasurer);
        _store = new AutosaveStore(ports.Folders.AutosaveFolder, _reader, ports.Logs.CreateLogger<AutosaveStore>());
        _autosave = new AutosaveScheduler(_store, AutosaveSnapshot, ports.Clock, ports.Worker, ports.Logs.CreateLogger<AutosaveScheduler>());
    }

    /// <summary>Gets the file the board was opened from or saved to, or null while it is untitled.</summary>
    public string? FilePath { get; private set; }

    /// <summary>Gets a value indicating whether the board has changed since it was last opened, saved or started new.</summary>
    public bool IsDirty { get; private set; }

    /// <summary>Gets a value indicating whether closing or replacing the board would lose something: it is dirty and not empty.</summary>
    public bool HasUnsavedWork => IsDirty && Board.Objects.Count > 0;

    /// <summary>Gets the file's name, or "Untitled".</summary>
    public string BoardName => FilePath is null ? UntitledName : Path.GetFileName(FilePath);

    /// <summary>Gets the window's title: <c>• &lt;name&gt; — Local Whiteboard</c>, where the dot means unsaved.</summary>
    public string Title => $"{(IsDirty ? "• " : string.Empty)}{BoardName} — Local Whiteboard";

    private Board Board => _session.Board;

    private INotifier Notifier => _session.Notifier;

    private string SuggestedName => FilePath is null ? DefaultFileName : Path.GetFileNameWithoutExtension(FilePath);

    private Question CloseQuestion => new(
        FilePath is null ? "Save this board before closing?" : $"Save changes to {BoardName}?",
        "Your changes will be lost if you don't save them.");

    private string? FolderOfFile => FilePath is not null && Path.GetDirectoryName(FilePath) is { } folder && Directory.Exists(folder) ? folder : null;

    /// <summary>
    /// Launch. A board named on the command line is opened, after the autosave left by the last session is kept as the
    /// previous autosave, so that it is not lost. Otherwise the autosave is restored, if it has anything on it or is from a newer version.
    /// </summary>
    /// <param name="boardToOpen">The board file named on the command line, or null.</param>
    /// <returns>A task that completes when the board is shown.</returns>
    public Task StartAsync(string? boardToOpen)
    {
        if (boardToOpen is not null)
        {
            _ = _store.BackUp();
            return OpenFileAsync(boardToOpen);
        }

        if (_store.TryRestore() is { } autosave)
        {
            Restore(autosave);
        }

        return Task.CompletedTask;
    }

    /// <summary>Ctrl+N: an empty, untitled board with the default view and look, after asking when there is unsaved work.</summary>
    /// <returns>A task that completes when the board is new, or the person said no.</returns>
    public async Task NewAsync()
    {
        _session.CommitPending();
        if (await MayDiscardAsync(new Question("Start a new board?", UnsavedMessage + " Use Save first to keep them."), "Discard and start new") == false)
        {
            return;
        }

        _session.Load(new BoardDocument([], new Dictionary<string, byte[]>()));
        BecomeFile(null);
        Notifier.Notify("New board", NoticeSeverity.Informational);
    }

    /// <summary>Ctrl+O: after asking when there is unsaved work, the person picks a board file, which is opened.</summary>
    /// <returns>A task that completes when the board is open, or opening it was cancelled, refused or failed.</returns>
    public Task OpenAsync() => OpenWithAsync(() => _fileDialogs.PickBoardToOpenAsync(OpenStartFolder()));

    /// <summary>
    /// Opens a given board file (named on the command line, dropped on the canvas, or handed over by a second launch), after
    /// asking when there is unsaved work.
    /// </summary>
    /// <param name="path">The board file.</param>
    /// <returns>A task that completes when the board is open, or opening it was cancelled, refused or failed.</returns>
    public Task OpenFileAsync(string path) => OpenWithAsync(() => Task.FromResult<string?>(Path.GetFullPath(path)));

    /// <summary>Ctrl+S: saves to the board's file, or asks where when it has none.</summary>
    /// <returns>True when the board was saved; false when the picker was cancelled or the save failed.</returns>
    public Task<bool> SaveAsync() => SaveToFileAsync(FilePath);

    /// <summary>Ctrl+Shift+S: asks where, then saves there.</summary>
    /// <returns>True when the board was saved; false when the picker was cancelled or the save failed.</returns>
    public Task<bool> SaveAsAsync() => SaveToFileAsync(null);

    /// <summary>Exports the whole board as a PNG picture, at most 8,000 px on a side.</summary>
    /// <returns>A task that completes when the picture is written, or exporting it was cancelled or failed.</returns>
    public Task ExportPngAsync() => NoticeOnFailure.RunAsync(Notifier, _log, "Could not export the picture: ", NoticeSeverity.Error, async () =>
    {
        _session.CommitPending();
        var objects = Board.Objects;
        if (Board.BoundsOf(objects) is not { } box)
        {
            Notifier.Notify("There is nothing on the board to export yet", NoticeSeverity.Informational);
            return;
        }

        var path = await _fileDialogs.PickSaveFileAsync(new SaveFileChoice(SaveStartFolder(), SuggestedName, ".png", "PNG picture"));
        if (path is null)
        {
            return;
        }

        var started = _clock.GetTimestamp();
        var layout = PictureLayout.Of(box, LargestExportSide);
        var pngBytes = await _renderer.RenderPngAsync(new PictureRequest(objects, layout, Board.Assets) { DarkBoard = _session.Look.Dark });
        await OnWorkerAsync(() => AtomicFile.WriteAllBytes(path, pngBytes));
        var milliseconds = _clock.GetElapsedTime(started).TotalMilliseconds;
        var file = Path.GetFileName(path);
        _log.Exported(file, layout.Width, layout.Height, pngBytes.Length, milliseconds);
        Notifier.Notify($"Exported {Path.GetFileName(path)} ({layout.Width} × {layout.Height})", NoticeSeverity.Informational);
    });

    /// <summary>The window is about to close. Text still being typed is committed first, as it counts as a change.</summary>
    /// <returns>True when it may close at once; false when it must stay open and <see cref="AskBeforeClosingAsync"/>.</returns>
    public bool CanCloseWithoutAsking()
    {
        _session.CommitPending();
        return _closeConfirmed || HasUnsavedWork == false;
    }

    /// <summary>
    /// Asks Save / Don't save / Cancel. Save saves, and a cancelled or failed save keeps the window open. Don't save forgets the
    /// autosave, so the changes do not come back at the next launch, and stops any further autosaving.
    /// </summary>
    /// <returns>True when the window is to close now; after that, <see cref="CanCloseWithoutAsking"/> says it may.</returns>
    public async Task<bool> AskBeforeClosingAsync()
    {
        var answer = await _dialogs.AskBeforeClosingAsync(CloseQuestion);
        if (answer == CloseAnswer.Save)
        {
            _closeConfirmed = await SaveAsync();
        }
        else if (answer == CloseAnswer.DontSave)
        {
            await _autosave.DiscardAsync();
            _closeConfirmed = true;
        }

        return _closeConfirmed;
    }

    /// <summary>
    /// The window has closed: the last autosave is written before the app exits, unless the person chose Don't save. It waits
    /// up to 10 s, after any autosave still being written; a last autosave that is not written in that time is reported.
    /// </summary>
    public void AutosaveBeforeExit()
    {
        if (_autosave.WriteBeforeExit() is { } reason)
        {
            var notice = $"Could not autosave your last changes: {reason}";
            _log.Failed(LogLevel.Error, notice, failure: null);
            Notifier.Notify(notice, NoticeSeverity.Error);
        }
    }

    /// <summary>Stops the wait for the next autosave.</summary>
    public void Dispose() => _autosave.Dispose();

    /// <summary>The objects or the look changed: the board is dirty, and the autosave is due. The session then shows the panels.</summary>
    internal void BoardChanged()
    {
        IsDirty = true;
        _autosave.Schedule();
    }

    /// <summary>The view changed: it is saved too, so a restored board opens where it was left, but it is not a change to the board.</summary>
    internal void ViewChanged() => _autosave.Schedule();

    private BoardDocument AutosaveSnapshot() =>
        _session.Snapshot() with { SourceFile = FilePath, Unsaved = IsDirty, SavedByNewerVersion = _savedByNewerVersion };

    private async Task OpenWithAsync(Func<Task<string?>> choosePath)
    {
        _session.CommitPending();
        await OpenOrSayWhyNotAsync(async () =>
        {
            if (await MayDiscardAsync(new Question("Open another board?", UnsavedMessage), "Discard and open") == false)
            {
                return;
            }

            if (await choosePath() is { } path)
            {
                await LoadFileAsync(path);
            }
        });
    }

    private async Task OpenOrSayWhyNotAsync(Func<Task> open)
    {
        try
        {
            await open();
        }
#pragma warning disable CA1031 // A file that is missing, locked or not a board fails in many ways; each becomes the same notice (ADR 0009).
        catch (Exception failure)
#pragma warning restore CA1031
        {
            OpenFailed(failure.Message, failure);
        }
    }

    /// <summary>An open failed: what failed replaces "Opening …" in the status line, and the error says why.</summary>
    private void OpenFailed(string reason, Exception? failure = null)
    {
        var notice = $"{OpenFailure}: {reason}";
        _log.Failed(LogLevel.Error, notice, failure);
        Notifier.Notify(OpenFailure, NoticeSeverity.Informational);
        Notifier.Notify(notice, NoticeSeverity.Error);
    }

    private async Task LoadFileAsync(string path)
    {
        if (OpenRefusal.ForSize(new FileInfo(path).Length) is { } tooBig)
        {
            OpenFailed(tooBig);
            return;
        }

        Notifier.Notify($"Opening {Path.GetFileName(path)}…", NoticeSeverity.Informational);
        var board = await OnWorkerAsync(() => ReadAndLog(path));
        if (OpenRefusal.ForContent(board) is { } overLimits)
        {
            OpenFailed(overLimits);
            return;
        }

        _session.Load(board);
        BecomeFile(path);
        Notifier.Notify(OpenedMessage(board.SkippedObjects), NoticeSeverity.Informational);
        MarkIfFromNewerVersion(board);
    }

    /// <summary>Writes the board to its file, and logs how big it is and how long it took.</summary>
    private void WriteAndLog(string path, BoardDocument board)
    {
        var started = _clock.GetTimestamp();
        AtomicFile.Write(path, stream => BoardFileWriter.Write(stream, board));
        var milliseconds = _clock.GetElapsedTime(started).TotalMilliseconds;
        var (file, bytes) = (Path.GetFileName(path), new FileInfo(path).Length);
        _log.Saved(file, bytes, milliseconds);
    }

    /// <summary>Reads and parses a board file, and logs how big it is and how long each took.</summary>
    private BoardDocument ReadAndLog(string path)
    {
        var started = _clock.GetTimestamp();
        var bytes = File.ReadAllBytes(path);
        var read = _clock.GetTimestamp();
        var board = _reader.Read(bytes);
        var (readMs, parseMs) = (_clock.GetElapsedTime(started, read).TotalMilliseconds, _clock.GetElapsedTime(read).TotalMilliseconds);
        var usage = BoardUsage.Of(board.Objects);
        var file = Path.GetFileName(path);
        _log.Read(file, bytes.Length, usage.Objects, usage.Points, board.SkippedObjects, readMs, parseMs);
        return board;
    }

    /// <summary>With unsaved work, asks whether to throw it away; without, there is nothing to ask.</summary>
    private async Task<bool> MayDiscardAsync(Question question, string actionText) =>
        HasUnsavedWork == false || await _dialogs.ConfirmAsync(question, actionText);

    private async Task<bool> SaveToFileAsync(string? path)
    {
        _session.CommitPending();
        var saved = false;
        await NoticeOnFailure.RunAsync(Notifier, _log, "Could not save the board: ", NoticeSeverity.Error, async () =>
        {
            path ??= await _fileDialogs.PickSaveFileAsync(new SaveFileChoice(SaveStartFolder(), SuggestedName, BoardFile.Extension, "Local Whiteboard"));
            if (path is null)
            {
                return;
            }

            var board = _session.Snapshot();
            await OnWorkerAsync(() => WriteAndLog(path, board));
            BecomeFile(path);
            _autosave.Schedule();
            Notifier.Notify($"Saved {BoardName}", NoticeSeverity.Informational);
            saved = true;
        });
        return saved;
    }

    private string OpenedMessage(int skippedObjects) => skippedObjects > 0
        ? $"Opened {BoardName}. {skippedObjects} damaged object(s) or group(s) could not be read and were left out."
        : $"Opened {BoardName}";

    /// <summary>Carries on with the autosave's file if it still exists, so Save goes on going to it, and with its unsaved state.</summary>
    private void Restore(BoardDocument autosave)
    {
        _session.Load(autosave);
        FilePath = autosave.SourceFile is { } source && File.Exists(source) ? source : null;
        IsDirty = FilePath is null || (autosave.Unsaved ?? true);
        _session.DocumentChanged();
        Notifier.Notify(FilePath is null ? "Restored your last session" : $"Reopened {BoardName}", NoticeSeverity.Informational);
        MarkIfFromNewerVersion(autosave);
    }

    /// <summary>Warns about a board from a newer version, and keeps that with it until it is saved or another takes its place.</summary>
    private void MarkIfFromNewerVersion(BoardDocument board)
    {
        _savedByNewerVersion = board.SavedByNewerVersion;
        if (_savedByNewerVersion)
        {
            Notifier.Notify(NewerVersionWarning, NoticeSeverity.Warning);
        }
    }

    private void BecomeFile(string? path)
    {
        FilePath = path;
        IsDirty = false;
        _savedByNewerVersion = false;
        _session.DocumentChanged();
    }

    private string OpenStartFolder() =>
        FolderOfFile ?? (Directory.Exists(_folders.MyWhiteboardsFolder) ? _folders.MyWhiteboardsFolder : _folders.DocumentsFolder);

    private string SaveStartFolder() => FolderOfFile ?? _folders.EnsureMyWhiteboardsFolder(_log);

    private Task<T> OnWorkerAsync<T>(Func<T> work) => Task.Factory.StartNew(work, CancellationToken.None, TaskCreationOptions.DenyChildAttach, _worker);

    private Task OnWorkerAsync(Action work) => Task.Factory.StartNew(work, CancellationToken.None, TaskCreationOptions.DenyChildAttach, _worker);
}
