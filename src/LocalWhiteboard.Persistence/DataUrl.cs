namespace LocalWhiteboard.Persistence;

/// <summary>Picture bytes as a <c>data:</c> URL. The type is sniffed from the first bytes when written, and ignored when read.</summary>
internal static class DataUrl
{
    /// <summary>The bytes as a base64 <c>data:</c> URL whose type is JPEG, GIF or BMP by their first bytes, and PNG otherwise.</summary>
    /// <param name="bytes">The picture's bytes.</param>
    /// <returns>The URL.</returns>
    public static string From(byte[] bytes) => $"data:{MimeTypeOf(bytes)};base64,{Convert.ToBase64String(bytes)}";

    /// <summary>The bytes in a base64 <c>data:</c> URL.</summary>
    /// <param name="url">The URL.</param>
    /// <returns>The bytes, or null when it is not a <c>data:</c> URL or not valid base64.</returns>
    public static byte[]? BytesOf(string url)
    {
        var comma = url.IndexOf(',', StringComparison.Ordinal);
        if (url.StartsWith("data:", StringComparison.Ordinal) == false || comma < 0)
        {
            return null;
        }

        try
        {
            return Convert.FromBase64String(url[(comma + 1)..]);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static string MimeTypeOf(byte[] bytes)
    {
        if (bytes.Length > 3 && bytes[0] == 0xFF && bytes[1] == 0xD8)
        {
            return "image/jpeg";
        }

        if (bytes.Length > 3 && bytes[0] == 0x47 && bytes[1] == 0x49)
        {
            return "image/gif";
        }

        return bytes.Length > 2 && bytes[0] == 0x42 && bytes[1] == 0x4D ? "image/bmp" : "image/png";
    }
}
