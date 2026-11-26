namespace LocalWhiteboard.Editor.Ports;

/// <summary>A file from outside the app: picked, dropped or on the clipboard. Its bytes are read only when needed.</summary>
public interface IExternalFile
{
    /// <summary>Gets the file's full path.</summary>
    string Path { get; }

    /// <summary>Reads the whole file.</summary>
    /// <returns>Its bytes.</returns>
    Task<byte[]> ReadAllBytesAsync();
}
