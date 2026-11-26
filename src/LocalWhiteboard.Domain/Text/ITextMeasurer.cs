using LocalWhiteboard.Domain.Objects.Styles;

namespace LocalWhiteboard.Domain.Text;

/// <summary>Measures text the way it will be drawn, so a text's frame matches its letters (ADR 0003).</summary>
public interface ITextMeasurer
{
    /// <summary>
    /// The size of a text: one unwrapped block with its lines split on newlines, or, with a wrap width, exactly that wide
    /// with the words flowing onto as many lines as they need. Bold and italic make letters wider; underline and alignment change nothing.
    /// </summary>
    /// <param name="text">The words.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="wrapWidth">The width to wrap at, or 0 for one unwrapped block.</param>
    /// <param name="style">How the text is set.</param>
    /// <returns>The width and height of the text.</returns>
    (float Width, float Height) Measure(string text, float fontSize, float wrapWidth, TextStyle style);
}
