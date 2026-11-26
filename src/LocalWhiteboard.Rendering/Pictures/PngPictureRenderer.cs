using System.Numerics;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Rendering.Drawing;
using LocalWhiteboard.Rendering.Objects;
using Microsoft.Extensions.Logging;
using Microsoft.Graphics.Canvas;

namespace LocalWhiteboard.Rendering.Pictures;

/// <summary>
/// Draws objects onto a PNG of their own, for Export PNG and Copy as picture: on the board colour, laid out as the request
/// says, with every picture decoded first. Nothing of the window (selection, handles, ruler) is in it.
/// </summary>
/// <param name="log">Where a picture that fails to decode is logged, as a warning; it is drawn as a placeholder.</param>
public sealed class PngPictureRenderer(ILogger log) : IPictureRenderer
{
    private const float Dpi = 96f;

    /// <inheritdoc/>
    public async Task<byte[]> RenderPngAsync(PictureRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var layout = request.Layout;
        var device = CanvasDevice.GetSharedDevice();
        var renderer = new BoardRenderer(assetId => request.Assets.GetValueOrDefault(assetId), () => { }, log) { DarkBoard = request.DarkBoard };
        try
        {
            await renderer.PreloadPicturesAsync(device, request.Objects);
            using var target = new CanvasRenderTarget(device, layout.Width, layout.Height, Dpi);
            using (var session = target.CreateDrawingSession())
            {
                session.Clear(request.DarkBoard ? BoardColors.Dark : BoardColors.Light);
                session.Transform = Matrix3x2.CreateTranslation(layout.OffsetX, layout.OffsetY) * Matrix3x2.CreateScale(layout.Scale);
                foreach (var boardObject in request.Objects)
                {
                    renderer.Draw(session, boardObject, layout.Scale);
                }
            }

            return await PngEncoding.EncodeAsync(target);
        }
        finally
        {
            renderer.ResetCaches();
        }
    }
}
