using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Editor.Properties;

namespace LocalWhiteboard.Rendering.Drawing;

/// <summary>The colour an object's ink is drawn in, and its conversion to a Windows colour.</summary>
public static class Ink
{
    /// <summary>The near-black ink the board starts with: the main palette's first colour.</summary>
    public static readonly Rgb Default = Palettes.Main[0];

    private static readonly Rgb _defaultOnDarkBoard = new(0xec, 0xec, 0xec);

    /// <summary>The colour ink is drawn in on a dark board: the default ink near-white, any other as it is. The stored colour never changes.</summary>
    /// <param name="color">The stored colour.</param>
    /// <returns>The colour to draw.</returns>
    public static Rgb OnDarkBoard(Rgb color) => color == Default ? _defaultOnDarkBoard : color;

    /// <summary>A Windows colour with the given opacity.</summary>
    /// <param name="color">The colour.</param>
    /// <param name="alpha">How opaque, from 0 to 1.</param>
    /// <returns>The Windows colour.</returns>
    public static Windows.UI.Color ToColor(Rgb color, float alpha = 1f) =>
        Windows.UI.Color.FromArgb((byte)Math.Clamp((int)MathF.Round(alpha * 255f), 0, 255), color.Red, color.Green, color.Blue);
}
