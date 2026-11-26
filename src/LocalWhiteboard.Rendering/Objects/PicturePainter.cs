using System.Runtime.InteropServices.WindowsRuntime;
using LocalWhiteboard.Domain.Objects;
using Microsoft.Extensions.Logging;
using Microsoft.Graphics.Canvas;
using Windows.Foundation;
using Windows.Storage.Streams;
using Windows.UI;

namespace LocalWhiteboard.Rendering.Objects;

/// <summary>
/// Draws pictures. Each asset is decoded once, in the background, and drawn as a placeholder until then; a picture that
/// fails to decode stays a placeholder and is never tried again, and is logged as a warning.
/// </summary>
internal sealed class PicturePainter
{
    private static readonly Color _placeholderFill = Color.FromArgb(40, 128, 128, 128);
    private static readonly Color _placeholderEdge = Color.FromArgb(120, 128, 128, 128);

    private readonly Func<string, byte[]?> _assetLookup;
    private readonly Action _invalidate;
    private readonly ILogger _log;
    private readonly Dictionary<string, CanvasBitmap> _bitmaps = [];
    private readonly HashSet<string> _loadingAssetIds = [];
    private readonly HashSet<string> _failedAssetIds = [];

    /// <summary>Initializes a new instance of the <see cref="PicturePainter"/> class.</summary>
    /// <param name="assetLookup">Returns the encoded bytes of an asset, or null.</param>
    /// <param name="invalidate">Asks for a redraw when a decode ends.</param>
    /// <param name="log">Where a picture that fails to decode is logged.</param>
    public PicturePainter(Func<string, byte[]?> assetLookup, Action invalidate, ILogger log)
    {
        _assetLookup = assetLookup;
        _invalidate = invalidate;
        _log = log;
    }

    /// <summary>Forgets the cache, whose resources belong to a lost device.</summary>
    public void Reset()
    {
        foreach (var bitmap in _bitmaps.Values)
        {
            bitmap.Dispose();
        }

        _bitmaps.Clear();
        _loadingAssetIds.Clear();
        _failedAssetIds.Clear();
    }

    /// <summary>Draws a picture, or its placeholder while it decodes, starting the decode if it has not started.</summary>
    /// <param name="session">The session to draw with.</param>
    /// <param name="picture">The picture.</param>
    public void Draw(CanvasDrawingSession session, PictureObject picture)
    {
        var frame = picture.Frame;
        var area = new Rect(frame.X, frame.Y, frame.Width, frame.Height);
        if (_bitmaps.TryGetValue(picture.AssetId, out var bitmap))
        {
            session.DrawImage(bitmap, area, bitmap.Bounds, 1f, CanvasImageInterpolation.HighQualityCubic);
            return;
        }

        session.FillRectangle(area, _placeholderFill);
        session.DrawRectangle(area, _placeholderEdge, 1f);
        if (ShouldStartLoading(picture.AssetId))
        {
            _ = LoadAsync(session.Device, picture.AssetId);
        }
    }

    /// <summary>Decodes every picture among the objects that is not decoded yet.</summary>
    /// <param name="device">The device to decode on.</param>
    /// <param name="objects">The objects.</param>
    /// <returns>A task that completes when each has decoded or failed to.</returns>
    public async Task PreloadAsync(CanvasDevice device, IEnumerable<BoardObject> objects)
    {
        foreach (var assetId in NotYetDecoded(objects))
        {
            await LoadAsync(device, assetId);
        }
    }

    private List<string> NotYetDecoded(IEnumerable<BoardObject> objects) =>
        [.. objects.OfType<PictureObject>().Select(picture => picture.AssetId).Distinct(StringComparer.Ordinal).Where(assetId => _bitmaps.ContainsKey(assetId) == false)];

    private bool ShouldStartLoading(string assetId) => _failedAssetIds.Contains(assetId) == false && _loadingAssetIds.Add(assetId);

    private async Task LoadAsync(CanvasDevice device, string assetId)
    {
        try
        {
            var bitmap = await DecodeAsync(device, assetId);
            if (bitmap is null)
            {
                return;
            }

            _bitmaps[assetId] = bitmap;
        }
#pragma warning disable CA1031 // Bytes that are not a picture fail in many ways; whatever the decoder throws, the picture stays a placeholder.
        catch (Exception failure)
#pragma warning restore CA1031
        {
            _failedAssetIds.Add(assetId);
            _log.PictureNotDecoded(assetId, failure);
        }
        finally
        {
            _loadingAssetIds.Remove(assetId);
        }

        _invalidate();
    }

    private async Task<CanvasBitmap?> DecodeAsync(CanvasDevice device, string assetId)
    {
        var bytes = _assetLookup(assetId);
        if (bytes is null)
        {
            return null;
        }

        using var stream = new InMemoryRandomAccessStream();
        await stream.WriteAsync(bytes.AsBuffer());
        stream.Seek(0);
        return await CanvasBitmap.LoadAsync(device, stream);
    }
}
