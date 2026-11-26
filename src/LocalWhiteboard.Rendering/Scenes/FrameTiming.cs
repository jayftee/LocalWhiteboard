namespace LocalWhiteboard.Rendering.Scenes;

/// <summary>How long one frame took to draw, and how much it drew, for the diagnostics log.</summary>
/// <param name="Milliseconds">How long the frame took, on the thread that drew it.</param>
/// <param name="Drawn">How many objects were in view, and so drawn.</param>
/// <param name="Total">How many objects were shown in all.</param>
/// <param name="Zoom">The view's zoom.</param>
public readonly record struct FrameTiming(double Milliseconds, int Drawn, int Total, float Zoom);
