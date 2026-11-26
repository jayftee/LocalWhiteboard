namespace LocalWhiteboard.Rendering.Drawing;

/// <summary>How wide a pressure-sensitive stroke is drawn where the pen pressed a given amount.</summary>
public static class PressureWidth
{
    /// <summary>The width drawn at a pressure: light pressure is thin, full pressure about 1.35 times the base width.</summary>
    /// <param name="baseWidth">The stroke's line width.</param>
    /// <param name="pressure">How hard the pen pressed, from 0 to 1.</param>
    /// <returns>The width to draw.</returns>
    public static float Of(float baseWidth, float pressure) => baseWidth * (0.25f + (1.1f * pressure));
}
