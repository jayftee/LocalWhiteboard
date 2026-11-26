using LocalWhiteboard.Domain.Objects.Styles;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Text;
using Windows.UI.Text;

namespace LocalWhiteboard.Rendering.Text;

/// <summary>The one font setup that text is both measured and drawn with, so a text's frame matches its letters.</summary>
public static class TextFormats
{
    /// <summary>The font family of every text and note.</summary>
    public const string FontFamily = "Segoe UI";

    /// <summary>A layout dimension that never constrains the text.</summary>
    public const float Unbounded = 100_000f;

    /// <summary>The format for a text or note.</summary>
    /// <param name="fontSize">The font size.</param>
    /// <param name="wrapping">Whether lines wrap at the layout's width.</param>
    /// <param name="style">Bold, italic, and where each line sits in the block.</param>
    /// <returns>A new format, which the caller disposes.</returns>
    public static CanvasTextFormat Create(float fontSize, CanvasWordWrapping wrapping, TextStyle style) => new()
    {
        FontFamily = FontFamily,
        FontSize = fontSize,
        FontWeight = new FontWeight { Weight = (ushort)(style.Bold ? 700 : 400) },
        FontStyle = style.Italic ? FontStyle.Italic : FontStyle.Normal,
        HorizontalAlignment = Alignment(style.Align),
        WordWrapping = wrapping,
    };

    /// <summary>Lays a text out in its format, at a width and as tall as it needs.</summary>
    /// <param name="resourceCreator">The device to lay it out on.</param>
    /// <param name="request">The words and how they are set.</param>
    /// <param name="width">The layout's width: the wrap width, or how wide the block is.</param>
    /// <returns>A new layout, which the caller owns.</returns>
    public static CanvasTextLayout Layout(ICanvasResourceCreator resourceCreator, TextLayoutRequest request, float width)
    {
        using var format = Create(request.FontSize, request.Wrapping, request.Style);
        return new CanvasTextLayout(resourceCreator, request.Text, format, width, Unbounded);
    }

    private static CanvasHorizontalAlignment Alignment(TextAlign align) => align switch
    {
        TextAlign.Center => CanvasHorizontalAlignment.Center,
        TextAlign.Right => CanvasHorizontalAlignment.Right,
        _ => CanvasHorizontalAlignment.Left,
    };
}
