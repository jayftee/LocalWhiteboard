using System.Runtime.InteropServices.WindowsRuntime;
using LocalWhiteboard.Editor.Ports;
using Windows.Storage;

namespace LocalWhiteboard.App.Adapters;

/// <summary>A file from outside the app: dropped, picked or on the clipboard. Its bytes are read only when the session needs them.</summary>
internal sealed class ExternalFile : IExternalFile
{
    private readonly Func<Task<byte[]>> _read;

    private ExternalFile(string path, Func<Task<byte[]>> read)
    {
        Path = path;
        _read = read;
    }

    /// <inheritdoc/>
    public string Path { get; }

    /// <summary>A file the system handed over, dropped or on the clipboard.</summary>
    /// <param name="file">The file.</param>
    /// <returns>The file as the session takes it.</returns>
    public static ExternalFile Of(StorageFile file) => new(file.Path, async () => (await FileIO.ReadBufferAsync(file)).ToArray());

    /// <summary>The files among items the system handed over; folders are left out.</summary>
    /// <param name="items">The items, dropped or on the clipboard.</param>
    /// <returns>The files, as the session takes them.</returns>
    public static IExternalFile[] AllOf(IEnumerable<IStorageItem> items) => items.OfType<StorageFile>().Select(file => (IExternalFile)Of(file)).ToArray();

    /// <summary>A file a picker returned by its path.</summary>
    /// <param name="path">The file's full path.</param>
    /// <returns>The file as the session takes it.</returns>
    public static ExternalFile At(string path) => new(path, () => File.ReadAllBytesAsync(path));

    /// <inheritdoc/>
    public Task<byte[]> ReadAllBytesAsync() => _read();
}
