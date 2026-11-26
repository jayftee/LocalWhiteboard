namespace LocalWhiteboard.Editor.Ports;

/// <summary>Decodes pictures, and shrinks very large ones.</summary>
public interface IImageDecoder
{
    /// <summary>
    /// Decodes an encoded picture. One whose longer side is over the largest side is shrunk to it and encoded again as PNG.
    /// It throws when the bytes are not a picture it can read.
    /// </summary>
    /// <param name="bytes">The encoded picture.</param>
    /// <param name="largestSide">The most pixels the picture may have across or down.</param>
    /// <returns>The picture's bytes and size, shrunk if it had to be.</returns>
    Task<DecodedPicture> DecodeAsync(ReadOnlyMemory<byte> bytes, int largestSide);
}
