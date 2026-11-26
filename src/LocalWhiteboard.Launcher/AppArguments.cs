namespace LocalWhiteboard.Launcher;

/// <summary>The arguments the launcher passes on to the app it starts.</summary>
internal static class AppArguments
{
    /// <summary>
    /// The launcher's arguments, with every existing file made a full path: the app runs from its unpacked folder, where a
    /// relative name would no longer find the file.
    /// </summary>
    /// <param name="arguments">The launcher's command-line arguments.</param>
    /// <param name="fileExists">Says whether a file exists.</param>
    /// <returns>The arguments for the app, in the same order.</returns>
    public static IReadOnlyList<string> For(IEnumerable<string> arguments, Func<string, bool> fileExists) =>
        [.. arguments.Select(argument => fileExists(argument) ? Path.GetFullPath(argument) : argument)];
}
