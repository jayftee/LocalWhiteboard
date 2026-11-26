using Windows.UI;

namespace LocalWhiteboard.Rendering.Drawing;

/// <summary>The colour of the board itself, light or dark.</summary>
public static class BoardColors
{
    /// <summary>Gets the light board: white.</summary>
    public static Color Light { get; } = Color.FromArgb(255, 255, 255, 255);

    /// <summary>Gets the dark board: a near-black grey.</summary>
    public static Color Dark { get; } = Color.FromArgb(255, 0x1e, 0x1f, 0x22);
}
