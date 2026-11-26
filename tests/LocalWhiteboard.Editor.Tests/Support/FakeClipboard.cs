using LocalWhiteboard.Editor.Ports;

namespace LocalWhiteboard.Editor.Tests.Support;

/// <summary>A clipboard that holds whatever a test puts on it and keeps what the session put there.</summary>
internal sealed class FakeClipboard : IClipboard
{
    public ClipboardContent Content { get; set; } = ClipboardContent.Empty;

    public List<string> TextsSet { get; } = [];

    public List<byte[]> PicturesSet { get; } = [];

    /// <summary>Gets or sets what setting text throws, as when another app holds the clipboard, or null.</summary>
    public Exception? SetTextFailure { get; set; }

    /// <summary>Gets or sets what reading throws, or null.</summary>
    public Exception? ReadFailure { get; set; }

    public void SetText(string text)
    {
        if (SetTextFailure is { } failure)
        {
            throw failure;
        }

        TextsSet.Add(text);
        Content = new ClipboardContent { Text = text };
    }

    public Task SetPictureAsync(byte[] pngBytes)
    {
        PicturesSet.Add(pngBytes);
        Content = new ClipboardContent { Picture = pngBytes };
        return Task.CompletedTask;
    }

    public Task<ClipboardContent> ReadAsync() => ReadFailure is { } failure ? Task.FromException<ClipboardContent>(failure) : Task.FromResult(Content);
}
