namespace LocalWhiteboard.Editor.Input;

/// <summary>One reading from the digitizer.</summary>
/// <param name="Position">Where the pointer was, in screen units.</param>
/// <param name="Pressure">How hard the pen pressed, from 0 to 1.</param>
public readonly record struct PointerSample((float X, float Y) Position, float Pressure);
