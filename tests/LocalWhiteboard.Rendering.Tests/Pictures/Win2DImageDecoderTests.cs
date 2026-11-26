using LocalWhiteboard.Rendering.Pictures;
using LocalWhiteboard.Rendering.Tests.Support;
using Microsoft.Graphics.Canvas;
using Windows.Storage.Streams;

namespace LocalWhiteboard.Rendering.Tests.Pictures;

/// <summary>Decoding a picture being added, and shrinking one that is very large.</summary>
[Trait("Category", "Graphics")]
public sealed class Win2DImageDecoderTests
{
    [GraphicsFact]
    public async Task A_4000_pixel_picture_is_shrunk_to_2400_pixels_as_a_PNG_of_that_size()
    {
        var bytes = await PngAsync(4_000, 1_000);

        var decoded = await new Win2DImageDecoder().DecodeAsync(bytes, 2_400);

        Assert.Equal((2_400, 600), (decoded.Width, decoded.Height));
        using var stored = await CanvasBitmap.LoadAsync(CanvasDevice.GetSharedDevice(), new MemoryStream(decoded.Bytes.ToArray()).AsRandomAccessStream());
        Assert.Equal((2_400u, 600u), (stored.SizeInPixels.Width, stored.SizeInPixels.Height));
    }

    [GraphicsFact]
    public async Task A_picture_within_the_largest_side_keeps_its_own_bytes()
    {
        var bytes = await PngAsync(300, 2_400);

        var decoded = await new Win2DImageDecoder().DecodeAsync(bytes, 2_400);

        Assert.Equal((300, 2_400), (decoded.Width, decoded.Height));
        Assert.Equal(bytes, decoded.Bytes.ToArray());
    }

    [GraphicsFact]
    public async Task Bytes_that_are_not_a_picture_throw()
    {
        await Assert.ThrowsAnyAsync<Exception>(() => new Win2DImageDecoder().DecodeAsync(new byte[] { 1, 2, 3, 4 }, 2_400));
    }

    private static async Task<byte[]> PngAsync(int width, int height)
    {
        using var target = new CanvasRenderTarget(CanvasDevice.GetSharedDevice(), width, height, 96f);
        using (var session = target.CreateDrawingSession())
        {
            session.Clear(Offscreen.White);
        }

        using var stream = new InMemoryRandomAccessStream();
        await target.SaveAsync(stream, CanvasBitmapFileFormat.Png);
        using var memory = new MemoryStream();
        await stream.AsStreamForRead().CopyToAsync(memory);
        return memory.ToArray();
    }
}
