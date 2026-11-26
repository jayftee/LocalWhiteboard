using System.Text;

namespace LocalWhiteboard.Persistence;

/// <summary>
/// Writes a file so that it is never left half-written. The data goes to a temporary file in the same folder, so the
/// final swap is a rename on one volume, and is forced to disk; only then does it replace the real file, in one step.
/// If anything fails (a crash, a full disk, the power going out) the real file is either still the old complete one or
/// already the new complete one, and a failure that the program survives leaves no temporary file behind.
/// </summary>
public static class AtomicFile
{
    private const string TempSuffix = ".saving";

    private const int BufferSize = 81920;

    private static readonly UTF8Encoding _utf8WithoutMark = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>Lets <paramref name="write"/> fill a stream, then swaps the result in as <paramref name="path"/>.</summary>
    /// <param name="path">The file to write.</param>
    /// <param name="write">What fills the stream. Whatever it throws is passed on, after the temporary file is removed.</param>
    public static void Write(string path, Action<Stream> write)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(write);
        var temp = path + TempSuffix;
        try
        {
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize, FileOptions.WriteThrough))
            {
                write(stream);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temp, path, overwrite: true);
        }
        catch
        {
            _ = TryDelete(temp);
            throw;
        }
    }

    /// <summary>Writes text as UTF-8 without a byte order mark.</summary>
    /// <param name="path">The file to write.</param>
    /// <param name="text">The text.</param>
    public static void WriteAllText(string path, string text) =>
        Write(path, stream =>
        {
            using var writer = new StreamWriter(stream, _utf8WithoutMark, BufferSize, leaveOpen: true);
            writer.Write(text);
        });

    /// <summary>Writes bytes as they are.</summary>
    /// <param name="path">The file to write.</param>
    /// <param name="bytes">The bytes.</param>
    public static void WriteAllBytes(string path, byte[] bytes) => Write(path, stream => stream.Write(bytes));

    /// <summary>Writes text on a worker thread, so a big board does not freeze the window while it is written.</summary>
    /// <param name="path">The file to write.</param>
    /// <param name="text">The text.</param>
    /// <returns>The write.</returns>
    public static Task WriteAllTextAsync(string path, string text) => Task.Run(() => WriteAllText(path, text));

    private static bool TryDelete(string temp)
    {
        try
        {
            File.Delete(temp);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
