using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Text;

namespace LocalWhiteboard.Domain.Tests.Support;

/// <summary>
/// Measures text without a graphics device, by simple fixed rules. Unwrapped, a character is half the font size wide
/// (bold 10% wider, italic 3% wider), with 10 units of margin, and a line is 1.25 times the font size tall. Wrapped, a line
/// holds as many whole characters as fit in the wrap width less the margin, and the text takes as many lines as that needs.
/// </summary>
internal sealed class FakeTextMeasurer : ITextMeasurer
{
    public static readonly FakeTextMeasurer Instance = new();

    private readonly float _characterWidth;

    public FakeTextMeasurer(float characterWidth = 0.5f) => _characterWidth = characterWidth;

    public (float Width, float Height) Measure(string text, float fontSize, float wrapWidth, TextStyle style)
    {
        var characterWidth = fontSize * _characterWidth * (style.Bold ? 1.1f : 1f) * (style.Italic ? 1.03f : 1f);
        if (wrapWidth <= 0f)
        {
            return ((text.Length * characterWidth) + 10, fontSize * 1.25f);
        }

        var perLine = Math.Max(1, (int)((wrapWidth - 10) / characterWidth));
        var lines = Math.Max(1, (int)Math.Ceiling(text.Length / (double)perLine));
        return (wrapWidth, lines * fontSize * 1.25f);
    }
}
