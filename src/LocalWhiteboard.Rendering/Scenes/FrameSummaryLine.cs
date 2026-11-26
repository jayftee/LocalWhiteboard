namespace LocalWhiteboard.Rendering.Scenes;

/// <summary>A second's worth of frames, summed up for the log.</summary>
/// <param name="Frames">How many frames were drawn.</param>
/// <param name="AverageMs">How long a frame took on average.</param>
/// <param name="SlowestMs">How long the slowest frame took.</param>
/// <param name="Last">The last frame: how much it drew, and at what zoom.</param>
public readonly record struct FrameSummaryLine(int Frames, double AverageMs, double SlowestMs, FrameTiming Last);
