namespace LocalWhiteboard.Launcher;

/// <summary>
/// The registry entries that make double-clicking a <c>.localwhiteboard</c> file open it with the launcher. They are the
/// current user's only, so no administrator rights are needed. The extension is the app's own: ".whiteboard" belongs to
/// Microsoft Whiteboard.
/// </summary>
internal static class FileTypeEntries
{
    /// <summary>The current user's file classes, under which every entry is written.</summary>
    public const string ClassesKey = @"Software\Classes";

    /// <summary>The file type's extension.</summary>
    public const string Extension = ".localwhiteboard";

    private const string ProgId = "LocalWhiteboard.Board";

    /// <summary>Gets the keys that unregistering removes, each with everything under it.</summary>
    public static IReadOnlyList<string> KeysToRemove { get; } = [ProgId, Extension];

    /// <summary>The entries that tie the extension to an exe, which the files then take their icon from.</summary>
    /// <param name="exe">The launcher's full path.</param>
    /// <returns>The entries, in the order they are written.</returns>
    public static IReadOnlyList<RegistryDefault> For(string exe) =>
    [
        new(Extension, ProgId),
        new(ProgId, "Local Whiteboard board"),
        new(ProgId + @"\DefaultIcon", $"\"{exe}\",0"),
        new(ProgId + @"\shell\open\command", $"\"{exe}\" \"%1\""),
    ];
}
