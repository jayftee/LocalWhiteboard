namespace LocalWhiteboard.Editor.Ruling;

/// <summary>Where the ruler lies, for drawing it. Its size is <see cref="Ruler.Length"/> by twice <see cref="Ruler.HalfThickness"/>.</summary>
/// <param name="Middle">The middle of the ruler, on the board.</param>
/// <param name="Angle">How far it is rotated about its middle, in radians.</param>
public readonly record struct RulerPose((float X, float Y) Middle, float Angle);
