using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Pictures;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Rendering.Drawing;
using LocalWhiteboard.Rendering.Pictures;
using LocalWhiteboard.Rendering.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Graphics.Canvas;
using Windows.UI;

namespace LocalWhiteboard.Rendering.Tests.Pictures;

/// <summary>The PNG of some objects, for Export PNG and Copy as picture.</summary>
[Trait("Category", "Graphics")]
public sealed class PngPictureRendererTests
{
    private static readonly Color _red = Color.FromArgb(255, 255, 0, 0);
    private static readonly Color _darkBoard = BoardColors.Dark;

    [GraphicsFact]
    public async Task The_PNG_of_a_selection_has_the_size_its_picture_layout_predicts()
    {
        var request = RequestFor([Box(100, 100, 300, 80), Box(500, 400, 60, 200)]);

        using var picture = await DecodeAsync(await new PngPictureRenderer(NullLogger.Instance).RenderPngAsync(request));

        Assert.Equal(new PictureLayout(2f, 1080, 1160, -60f, -60f), request.Layout);
        Assert.Equal((1080u, 1160u), (picture.SizeInPixels.Width, picture.SizeInPixels.Height));
    }

    [GraphicsFact]
    public async Task The_objects_are_drawn_on_the_board_colour_and_the_margin_is_left_empty()
    {
        var request = RequestFor([Box(0, 0, 50, 50)]) with { DarkBoard = true };

        using var picture = await DecodeAsync(await new PngPictureRenderer(NullLogger.Instance).RenderPngAsync(request));

        Assert.Equal(_darkBoard, picture.GetPixelColors(5, 5, 1, 1)[0]);
        Assert.NotEqual(_darkBoard, picture.GetPixelColors(130, 130, 1, 1)[0]);
    }

    [GraphicsFact]
    public async Task Pictures_are_decoded_before_drawing_so_none_is_left_a_placeholder()
    {
        var assets = new Dictionary<string, byte[]> { ["asset"] = await Offscreen.SolidPngAsync(_red) };
        var objects = new BoardObject[] { new PictureObject("asset", new Bounds(0, 0, 100, 100)) };
        var request = new PictureRequest(objects, PictureLayout.Of(new Bounds(0, 0, 100, 100), 4096), assets);

        using var picture = await DecodeAsync(await new PngPictureRenderer(NullLogger.Instance).RenderPngAsync(request));

        Assert.Equal(_red, picture.GetPixelColors(180, 180, 1, 1)[0]);
    }

    private static PictureRequest RequestFor(BoardObject[] objects) =>
        new(objects, PictureLayout.Of(Board.BoundsOf(objects)!.Value, 4096), TestBoards.NoAssets);

    private static ShapeObject Box(float left, float top, float width, float height) => new(
        ShapeKind.Rectangle, new ShapeCorners(left, top, left + width, top + height), new ShapeAppearance(TestColors.Red, 0f, Fill: true));

    private static async Task<CanvasBitmap> DecodeAsync(byte[] pngBytes)
    {
        using var stream = new MemoryStream(pngBytes);
        return await CanvasBitmap.LoadAsync(CanvasDevice.GetSharedDevice(), stream.AsRandomAccessStream());
    }
}
