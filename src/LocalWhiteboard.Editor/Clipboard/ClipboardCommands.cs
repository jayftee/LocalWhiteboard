using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Editor.Pictures;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Selection;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Tools;
using Microsoft.Extensions.Logging;

namespace LocalWhiteboard.Editor.Clipboard;

/// <summary>
/// Copy, cut and paste. A copy keeps the objects inside the app and puts a marker text on the system clipboard; a paste
/// takes whatever the clipboard holds that the board can show.
/// </summary>
public sealed class ClipboardCommands
{
    /// <summary>The text that says the objects copied inside the app are still the latest thing on the clipboard.</summary>
    internal const string Marker = "__local_whiteboard_objects__";

    private const float LargestCopySide = 4000f;

    private readonly EditorSession _session;
    private readonly IClipboard _clipboard;
    private readonly IPictureRenderer _renderer;
    private readonly ILogger _log;
    private IReadOnlyList<BoardObject> _copiedObjects = [];

    /// <summary>Initializes a new instance of the <see cref="ClipboardCommands"/> class.</summary>
    /// <param name="session">The session the commands act on.</param>
    /// <param name="ports">The clipboard and the picture renderer.</param>
    internal ClipboardCommands(EditorSession session, EditorPorts ports)
    {
        _session = session;
        _clipboard = ports.Clipboard;
        _renderer = ports.PictureRenderer;
        _log = ports.Logs.CreateLogger<ClipboardCommands>();
    }

    private Board Board => _session.Board;

    private INotifier Notifier => _session.Notifier;

    /// <summary>
    /// Ctrl+C: keeps the selected objects, and puts the marker text on the clipboard. With nothing selected the app keeps
    /// nothing and the clipboard is left alone. A clipboard held by another app does not stop the copy inside this one; it is
    /// logged as a warning.
    /// </summary>
    public void Copy()
    {
        _copiedObjects = _session.SelectedObjects();
        if (_copiedObjects.Count == 0)
        {
            return;
        }

        try
        {
            _clipboard.SetText(Marker);
        }
#pragma warning disable CA1031 // Another app can hold the clipboard; the copy inside this app still works.
        catch (Exception failure)
#pragma warning restore CA1031
        {
            _log.CopyNotOnClipboard(failure);
        }
    }

    /// <summary>Ctrl+X: copies the selection, then deletes it.</summary>
    public void Cut()
    {
        Copy();
        _session.Commands.Delete();
    }

    /// <summary>
    /// Ctrl+V. In this order: a picture (a bitmap, to the system) becomes a picture on the board; picture files become pictures; the marker pastes the objects copied
    /// in the app; other text becomes a new text at the view centre, made as the Text tool makes one; and with none of these,
    /// the copied objects are pasted.
    /// </summary>
    /// <returns>A task that completes when the paste has finished or failed.</returns>
    public Task PasteAsync() => NoticeOnFailure.RunAsync(Notifier, _log, "Paste failed: ", NoticeSeverity.Informational, async () =>
    {
        var content = await _clipboard.ReadAsync();
        var middle = _session.Viewport.MiddleOnBoard;
        if (content.Picture is { } picture)
        {
            await _session.Pictures.AddAsync(picture, middle);
        }
        else if (content.Files is { } files)
        {
            await _session.Pictures.AddFilesAsync([.. files.Where(file => PictureFiles.IsPicture(file.Path))], middle);
        }
        else if (content.Text is { } text && text != Marker)
        {
            PasteText(text, middle);
        }
        else
        {
            PasteCopied();
        }
    });

    /// <summary>
    /// Ctrl+Shift+C: copies the selection, or the whole board when nothing is selected, as a PNG picture, at most 4,000 px on a
    /// side.
    /// </summary>
    /// <returns>A task that completes when the picture is on the clipboard, or the copy has failed.</returns>
    public Task CopyAsPictureAsync() => NoticeOnFailure.RunAsync(Notifier, _log, "Could not copy the picture: ", NoticeSeverity.Warning, async () =>
    {
        _session.TextEdit.Commit();
        var selectedObjects = _session.SelectedObjects();
        var objects = PictureLayout.ObjectsToCopy(selectedObjects, Board.Objects);
        if (Board.BoundsOf(objects) is not { } box)
        {
            Notifier.Notify("There is nothing on the board to copy yet", NoticeSeverity.Informational);
            return;
        }

        var layout = PictureLayout.Of(box, LargestCopySide);
        var pngBytes = await _renderer.RenderPngAsync(new PictureRequest(objects, layout, Board.Assets) { DarkBoard = _session.Look.Dark });
        await _clipboard.SetPictureAsync(pngBytes);
        var copied = selectedObjects.Count > 0 ? "the selection" : "the whole board";
        Notifier.Notify($"Copied {copied} as a picture ({layout.Width} × {layout.Height})", NoticeSeverity.Informational);
    });

    private void PasteCopied()
    {
        if (_copiedObjects.Count == 0)
        {
            return;
        }

        _copiedObjects = SelectionCommands.OffsetCopies(_copiedObjects);
        _session.Commands.AddAndSelect(_copiedObjects);
    }

    private void PasteText(string text, (float X, float Y) middle)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        _session.Commands.AddAndSelect([TextTool.NewText(_session, text, middle)]);
    }
}
