using System.Globalization;
using System.Text;
using LocalWhiteboard.Editor.Ports;

namespace LocalWhiteboard.Editor.Tests.Support;

/// <summary>
/// Decodes the fake pictures <see cref="Encode"/> makes: their bytes are the text "width x height", then any zero bytes of
/// padding. It shrinks a picture over the largest side as the real one does, into new bytes, and throws for any other bytes.
/// </summary>
internal sealed class FakeImageDecoder : IImageDecoder
{
    public List<int> LargestSidesAsked { get; } = [];

    public static byte[] Encode(int width, int height, int paddedTo = 0)
    {
        var header = Encoding.UTF8.GetBytes(string.Create(CultureInfo.InvariantCulture, $"{width} x {height}"));
        var encoded = new byte[Math.Max(header.Length, paddedTo)];
        header.CopyTo(encoded, 0);
        return encoded;
    }

    public Task<DecodedPicture> DecodeAsync(ReadOnlyMemory<byte> bytes, int largestSide)
    {
        LargestSidesAsked.Add(largestSide);
        var headerLength = bytes.Span.IndexOf((byte)0) is var zero and >= 0 ? zero : bytes.Length;
        var parts = Encoding.UTF8.GetString(bytes.Span[..headerLength]).Split(" x ");
        if (parts.Length != 2 || int.TryParse(parts[0], CultureInfo.InvariantCulture, out var width) == false
            || int.TryParse(parts[1], CultureInfo.InvariantCulture, out var height) == false)
        {
            return Task.FromException<DecodedPicture>(new InvalidDataException("The bytes are not a picture."));
        }

        if (Math.Max(width, height) <= largestSide)
        {
            return Task.FromResult(new DecodedPicture(bytes, width, height));
        }

        var shrink = (float)largestSide / Math.Max(width, height);
        int shrunkWidth = Math.Max(1, (int)(width * shrink)), shrunkHeight = Math.Max(1, (int)(height * shrink));
        return Task.FromResult(new DecodedPicture(Encode(shrunkWidth, shrunkHeight), shrunkWidth, shrunkHeight));
    }
}
