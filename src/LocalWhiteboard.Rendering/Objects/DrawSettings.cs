using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Rendering.Drawing;

namespace LocalWhiteboard.Rendering.Objects;

/// <summary>What every object in one frame is drawn with.</summary>
/// <param name="Zoom">How many screen pixels one board unit covers.</param>
/// <param name="Detail">1 for full detail; larger draws bigger strokes coarsely too.</param>
/// <param name="DarkBoard">Whether the board is dark, so the default ink is drawn near-white.</param>
internal readonly record struct DrawSettings(float Zoom, float Detail, bool DarkBoard)
{
    /// <summary>The colour to draw an ink colour in on this board.</summary>
    /// <param name="color">The stored colour.</param>
    /// <returns>The colour to draw.</returns>
    public Rgb Shown(Rgb color) => DarkBoard ? Ink.OnDarkBoard(color) : color;
}
