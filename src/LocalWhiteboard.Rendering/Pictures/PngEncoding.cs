using Microsoft.Graphics.Canvas;
using Windows.Storage.Streams;

namespace LocalWhiteboard.Rendering.Pictures;

/// <summary>Encodes what was drawn offscreen as PNG bytes.</summary>
internal static class PngEncoding
{
    /// <summary>The PNG of a render target.</summary>
    /// <param name="target">What was drawn.</param>
    /// <returns>The encoded bytes.</returns>
    public static async Task<byte[]> EncodeAsync(CanvasRenderTarget target)
    {
        using var stream = new InMemoryRandomAccessStream();
        await target.SaveAsync(stream, CanvasBitmapFileFormat.Png);
        using var memory = new MemoryStream();
        await stream.AsStreamForRead().CopyToAsync(memory);
        return memory.ToArray();
    }
}
