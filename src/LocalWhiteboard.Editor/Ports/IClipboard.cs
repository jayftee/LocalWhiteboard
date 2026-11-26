namespace LocalWhiteboard.Editor.Ports;

/// <summary>The system clipboard.</summary>
public interface IClipboard
{
    /// <summary>Puts plain text on the clipboard. It may throw when another app holds the clipboard.</summary>
    /// <param name="text">The text.</param>
    void SetText(string text);

    /// <summary>Puts a PNG picture on the clipboard and hands it to the system, so that it outlives the app.</summary>
    /// <param name="pngBytes">The encoded picture.</param>
    /// <returns>A task that completes when the picture is on the clipboard.</returns>
    Task SetPictureAsync(byte[] pngBytes);

    /// <summary>Reads what is on the clipboard.</summary>
    /// <returns>Every kind of content the clipboard holds that the board can paste.</returns>
    Task<ClipboardContent> ReadAsync();
}
