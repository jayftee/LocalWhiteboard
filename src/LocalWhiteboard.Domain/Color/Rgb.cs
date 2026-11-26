using System.Globalization;

namespace LocalWhiteboard.Domain.Color;

/// <summary>An opaque colour. How see-through an object is depends on its tool, not on its colour.</summary>
/// <param name="Red">The red channel.</param>
/// <param name="Green">The green channel.</param>
/// <param name="Blue">The blue channel.</param>
public readonly record struct Rgb(byte Red, byte Green, byte Blue)
{
    /// <summary>Reads a colour written as <c>#rrggbb</c> or <c>#rgb</c>. Surrounding spaces and the hash are optional.</summary>
    /// <param name="text">The colour as text.</param>
    /// <returns>The colour.</returns>
    /// <exception cref="FormatException">The text does not have three or six hexadecimal digits.</exception>
    public static Rgb Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var digits = text.Trim().TrimStart('#');
        if (digits.Length == 3)
        {
            digits = string.Concat(digits.Select(digit => new string(digit, 2)));
        }

        if (digits.Length != 6)
        {
            throw new FormatException($"Bad colour '{text}'.");
        }

        return new Rgb(Channel(digits, 0), Channel(digits, 2), Channel(digits, 4));
    }

    /// <summary>Writes the colour as lower-case <c>#rrggbb</c>.</summary>
    /// <returns>The colour as text.</returns>
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"#{Red:x2}{Green:x2}{Blue:x2}");

    private static byte Channel(string digits, int start) => Convert.ToByte(digits.Substring(start, 2), 16);
}
