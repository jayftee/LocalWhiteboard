namespace LocalWhiteboard.Editor.Ports;

/// <summary>A decoded picture: the bytes to store and its size in pixels.</summary>
/// <param name="Bytes">The encoded picture to store: the original, or a smaller PNG when it had to be shrunk.</param>
/// <param name="Width">Its width, in pixels.</param>
/// <param name="Height">Its height, in pixels.</param>
public sealed record DecodedPicture(ReadOnlyMemory<byte> Bytes, int Width, int Height);
