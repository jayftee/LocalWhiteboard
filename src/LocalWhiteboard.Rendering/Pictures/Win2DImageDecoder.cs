using LocalWhiteboard.Editor.Ports;
using Microsoft.Graphics.Canvas;
using Windows.Foundation;

namespace LocalWhiteboard.Rendering.Pictures;

/// <summary>Decodes pictures with Win2D, and redraws one whose longer side is too long at that side, as a PNG.</summary>
public sealed class Win2DImageDecoder : IImageDecoder
{
    private const float Dpi = 96f;

    /// <inheritdoc/>
    public async Task<DecodedPicture> DecodeAsync(ReadOnlyMemory<byte> bytes, int largestSide)
    {
        var device = CanvasDevice.GetSharedDevice();
        using var source = new MemoryStream(bytes.ToArray());
        using var bitmap = await CanvasBitmap.LoadAsync(device, source.AsRandomAccessStream());
        int width = (int)bitmap.SizeInPixels.Width, height = (int)bitmap.SizeInPixels.Height;
        if (Math.Max(width, height) <= largestSide)
        {
            return new DecodedPicture(bytes, width, height);
        }

        var shrink = (float)largestSide / Math.Max(width, height);
        int shrunkWidth = Math.Max(1, (int)(width * shrink)), shrunkHeight = Math.Max(1, (int)(height * shrink));
        using var target = new CanvasRenderTarget(device, shrunkWidth, shrunkHeight, Dpi);
        using (var session = target.CreateDrawingSession())
        {
            session.DrawImage(bitmap, new Rect(0, 0, shrunkWidth, shrunkHeight));
        }

        return new DecodedPicture(await PngEncoding.EncodeAsync(target), shrunkWidth, shrunkHeight);
    }
}
