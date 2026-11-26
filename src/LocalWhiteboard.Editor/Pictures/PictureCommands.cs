using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Snapping;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Tools;
using LocalWhiteboard.Persistence;
using Microsoft.Extensions.Logging;

namespace LocalWhiteboard.Editor.Pictures;

/// <summary>
/// Adding pictures from the Image tool's picker, a drop or a paste. Each is decoded, shrunk when very large, fitted to at most
/// 500 units centred on its target, then selected, with the tool switched to Select. Several land 30 units apart.
/// </summary>
public sealed class PictureCommands
{
    private const int LargestStoredSide = 2400;
    private const float LargestNewSide = 500f;
    private const float NextFileStep = 30f;

    private readonly EditorSession _session;
    private readonly IImageDecoder _decoder;
    private readonly IFileDialogs _dialogs;
    private readonly ILogger _log;

    /// <summary>Initializes a new instance of the <see cref="PictureCommands"/> class.</summary>
    /// <param name="session">The session the pictures go to.</param>
    /// <param name="ports">The image decoder and the file pickers.</param>
    internal PictureCommands(EditorSession session, EditorPorts ports)
    {
        _session = session;
        _decoder = ports.ImageDecoder;
        _dialogs = ports.FileDialogs;
        _log = ports.Logs.CreateLogger<PictureCommands>();
    }

    private Board Board => _session.Board;

    /// <summary>
    /// Files dropped on the canvas: pictures are added from the drop point on, up to the first board file, which is opened. The
    /// files after it are ignored.
    /// </summary>
    /// <param name="files">The files dropped.</param>
    /// <param name="position">Where they were dropped, on the screen.</param>
    /// <returns>A task that completes when the drop has been dealt with, or has failed.</returns>
    public Task DropAsync(IReadOnlyList<IExternalFile> files, (float X, float Y) position) =>
        NoticeOnFailure.RunAsync(_session.Notifier, _log, "Drop failed: ", NoticeSeverity.Informational, async () =>
        {
            ArgumentNullException.ThrowIfNull(files);
            var beforeBoardFiles = files.TakeWhile(file => BoardFile.IsBoardFile(file.Path) == false).ToList();
            await AddFilesAsync([.. beforeBoardFiles.Where(file => PictureFiles.IsPicture(file.Path))], _session.Viewport.ToBoard(position));
            if (beforeBoardFiles.Count < files.Count)
            {
                await _session.Document.OpenFileAsync(files[beforeBoardFiles.Count].Path);
            }
        });

    /// <summary>The Image tool's click: the person picks pictures, which are added from the click on.</summary>
    /// <param name="target">Where the first picture is centred, on the board.</param>
    /// <returns>A task that completes when the pictures have been added, or picking them has failed.</returns>
    internal Task PickAsync((float X, float Y) target) =>
        NoticeOnFailure.RunAsync(_session.Notifier, _log, "Could not open the picture: ", NoticeSeverity.Informational, async () =>
            await AddFilesAsync(await _dialogs.PickPicturesAsync(), target));

    /// <summary>Adds picture files, the first centred on the target and each next one 30 units further down and right.</summary>
    /// <param name="files">The picture files.</param>
    /// <param name="target">Where the first is centred, on the board.</param>
    /// <returns>A task that completes when they have been added. Reading a file may fail.</returns>
    internal async Task AddFilesAsync(IReadOnlyList<IExternalFile> files, (float X, float Y) target)
    {
        foreach (var file in files)
        {
            await AddAsync(await file.ReadAllBytesAsync(), target);
            target = Next(target);
        }
    }

    /// <summary>
    /// Decodes a picture, shrinking it when its longer side is over 2,400 px, and adds it centred on the target unless the
    /// board refuses it, which a notice explains.
    /// </summary>
    /// <param name="bytes">The encoded picture.</param>
    /// <param name="target">Where it is centred, on the board.</param>
    /// <returns>A task that completes when it has been added, refused, or has failed.</returns>
    internal Task AddAsync(ReadOnlyMemory<byte> bytes, (float X, float Y) target) =>
        NoticeOnFailure.RunAsync(_session.Notifier, _log, "Could not add the picture: ", NoticeSeverity.Informational, async () =>
        {
            var decoded = await _decoder.DecodeAsync(bytes, LargestStoredSide);
            var stored = decoded.Bytes.ToArray();
            if (Board.PictureRefusal(stored) is { } refusal)
            {
                _session.Notifier.Notify(refusal, NoticeSeverity.Warning);
                return;
            }

            var frame = FrameFor(decoded, target);
            if (_session.Commands.AddAndSelect([new PictureObject(Board.AddAsset(stored), frame)]))
            {
                _session.SetTool(SelectTool.Instance);
            }
        });

    private static (float X, float Y) Next((float X, float Y) target) => (target.X + NextFileStep, target.Y + NextFileStep);

    /// <summary>At most 500 units on its longer side, centred on the target, its top-left on the grid with snap on, and inside the workspace.</summary>
    private Bounds FrameFor(DecodedPicture decoded, (float X, float Y) target)
    {
        var fit = MathF.Min(1f, LargestNewSide / Math.Max(decoded.Width, decoded.Height));
        float width = decoded.Width * fit, height = decoded.Height * fit;
        var corner = (X: target.X - (width / 2), Y: target.Y - (height / 2));
        if (_session.SnapToGrid)
        {
            corner = GridSnap.To(corner);
        }

        const float Edge = BoardLimits.WorkspaceExtent;
        return new Bounds(Math.Clamp(corner.X, -Edge, Edge - width), Math.Clamp(corner.Y, -Edge, Edge - height), width, height);
    }
}
