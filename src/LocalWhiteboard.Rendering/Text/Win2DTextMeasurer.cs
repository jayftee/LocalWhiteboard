using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Text;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Text;

namespace LocalWhiteboard.Rendering.Text;

/// <summary>Measures text with Win2D, in the format it is drawn with (ADR 0003).</summary>
public sealed class Win2DTextMeasurer : ITextMeasurer
{
    private const float MinUnwrappedWidth = 10f;
    private const float MinLineHeight = 1.25f;

    private readonly ICanvasResourceCreator _resourceCreator;

    /// <summary>Initializes a new instance of the <see cref="Win2DTextMeasurer"/> class.</summary>
    /// <param name="resourceCreator">The device to lay text out on, or null for the shared device.</param>
    public Win2DTextMeasurer(ICanvasResourceCreator? resourceCreator = null) =>
        _resourceCreator = resourceCreator ?? CanvasDevice.GetSharedDevice();

    /// <summary>
    /// The size of a text. An empty text measures as one space. A wrapped text is exactly its wrap width wide; an unwrapped
    /// one at least 10 wide. Either is at least one line (1.25 times the font size) tall.
    /// </summary>
    /// <param name="text">The words.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="wrapWidth">The width to wrap at, or 0 for one unwrapped block.</param>
    /// <param name="style">How the text is set; its alignment and underline change nothing.</param>
    /// <returns>The width and height.</returns>
    public (float Width, float Height) Measure(string text, float fontSize, float wrapWidth, TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(text);
        var words = text.Length == 0 ? " " : text;
        var setting = style with { Align = TextAlign.Left, Underline = false };
        if (wrapWidth > 0f)
        {
            return (wrapWidth, AtLeastOneLine(LayoutSize(new TextLayoutRequest(words, fontSize, setting, CanvasWordWrapping.Wrap), wrapWidth).Height, fontSize));
        }

        var (width, height) = LayoutSize(new TextLayoutRequest(words, fontSize, setting, CanvasWordWrapping.NoWrap), TextFormats.Unbounded);
        return (MathF.Max(width, MinUnwrappedWidth), AtLeastOneLine(height, fontSize));
    }

    private static float AtLeastOneLine(float height, float fontSize) => MathF.Max(height, fontSize * MinLineHeight);

    private (float Width, float Height) LayoutSize(TextLayoutRequest request, float width)
    {
        using var layout = TextFormats.Layout(_resourceCreator, request, width);
        var bounds = layout.LayoutBounds;
        return ((float)bounds.Width, (float)bounds.Height);
    }
}
