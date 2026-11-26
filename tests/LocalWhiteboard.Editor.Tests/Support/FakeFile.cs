using LocalWhiteboard.Editor.Ports;

namespace LocalWhiteboard.Editor.Tests.Support;

/// <summary>A file from outside the app, held in memory. Reading it throws when it was made with a failure.</summary>
internal sealed class FakeFile(string path, byte[] bytes, Exception? readFailure = null) : IExternalFile
{
    public string Path { get; } = path;

    /// <summary>A picture file the fake decoder reads as the given size.</summary>
    public static FakeFile Picture(string path, int width, int height) => new(path, FakeImageDecoder.Encode(width, height));

    public Task<byte[]> ReadAllBytesAsync() => readFailure is null ? Task.FromResult(bytes) : Task.FromException<byte[]>(readFailure);
}
