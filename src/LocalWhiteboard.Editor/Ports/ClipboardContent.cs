namespace LocalWhiteboard.Editor.Ports;

/// <summary>What the clipboard holds, in each form the board can paste. The session decides which one to use.</summary>
public sealed record ClipboardContent
{
    /// <summary>Gets nothing the board can paste.</summary>
    public static ClipboardContent Empty { get; } = new();

    /// <summary>Gets the encoded picture (a bitmap, to the system), or null when there is none.</summary>
    public ReadOnlyMemory<byte>? Picture { get; init; }

    /// <summary>Gets the files, or null when the clipboard holds no files at all.</summary>
    public IReadOnlyList<IExternalFile>? Files { get; init; }

    /// <summary>Gets the plain text, or null when there is none.</summary>
    public string? Text { get; init; }
}
