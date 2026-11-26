using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Startup;

/// <summary>What a launch was asked to open, from its command line.</summary>
public static class LaunchArguments
{
    /// <summary>
    /// The first argument that is a board file and exists: a double-click, a drop onto the exe, or "Open with". Other
    /// arguments are passed over.
    /// </summary>
    /// <param name="arguments">The command-line arguments, without the exe's own path.</param>
    /// <param name="fileExists">Says whether a file exists.</param>
    /// <returns>That board's full path, or null to restore the autosave.</returns>
    public static string? BoardToOpen(IEnumerable<string> arguments, Func<string, bool> fileExists)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(fileExists);
        return arguments.FirstOrDefault(argument => BoardFile.IsBoardFile(argument) && fileExists(argument)) is { } board
            ? Path.GetFullPath(board)
            : null;
    }
}
