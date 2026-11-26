using Microsoft.Graphics.Canvas;
using Windows.Storage.Streams;
using Windows.UI;

namespace LocalWhiteboard.Rendering.Tests.Support;

/// <summary>A 200 by 200 pixel offscreen canvas, one pixel per board unit, for reading back what was drawn.</summary>
internal sealed class Offscreen : IDisposable
{
    public const int Size = 200;

    public static readonly Color White = Color.FromArgb(255, 255, 255, 255);

    private readonly CanvasRenderTarget _target;

    public Offscreen(CanvasDevice? device = null)
    {
        Device = device ?? CanvasDevice.GetSharedDevice();
        _target = new CanvasRenderTarget(Device, Size, Size, 96f);
    }

    public CanvasDevice Device { get; }

    public static async Task<byte[]> SolidPngAsync(Color color)
    {
        using var picture = new CanvasRenderTarget(CanvasDevice.GetSharedDevice(), 4, 4, 96f);
        using (var session = picture.CreateDrawingSession())
        {
            session.Clear(color);
        }

        using var stream = new InMemoryRandomAccessStream();
        await picture.SaveAsync(stream, CanvasBitmapFileFormat.Png);
        var bytes = new byte[stream.Size];
        using var reader = new DataReader(stream.GetInputStreamAt(0));
        await reader.LoadAsync((uint)stream.Size);
        reader.ReadBytes(bytes);
        return bytes;
    }

    public void Draw(Action<CanvasDrawingSession> draw, Color background)
    {
        using var session = _target.CreateDrawingSession();
        session.Clear(background);
        draw(session);
    }

    public Color PixelAt(int across, int down) => _target.GetPixelColors(across, down, 1, 1)[0];

    public void Dispose() => _target.Dispose();
}
