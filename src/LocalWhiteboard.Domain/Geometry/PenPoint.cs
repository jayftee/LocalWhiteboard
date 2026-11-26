namespace LocalWhiteboard.Domain.Geometry;

/// <summary>A point sampled by the pen, with how hard it was pressed.</summary>
/// <param name="X">Where it is across.</param>
/// <param name="Y">Where it is down.</param>
/// <param name="Pressure">How hard the pen pressed, from 0 to 1; a pressed mouse gives 0.5.</param>
public readonly record struct PenPoint(float X, float Y, float Pressure);
