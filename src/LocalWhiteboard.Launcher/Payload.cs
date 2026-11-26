namespace LocalWhiteboard.Launcher;

/// <summary>The files the build embeds in the launcher: the app as a zip, and its id.</summary>
internal static class Payload
{
    /// <summary>Opens the zip that holds the whole app.</summary>
    /// <returns>The zip's contents.</returns>
    /// <exception cref="InvalidOperationException">The zip is missing, so this copy cannot start.</exception>
    public static Stream OpenZip() => Open("payload.zip", "This copy of Local Whiteboard is missing its app files.");

    /// <summary>Reads the id the build stamped on the zip.</summary>
    /// <returns>The stamped text.</returns>
    /// <exception cref="InvalidOperationException">The id is missing, so this copy is incomplete.</exception>
    public static string ReadId()
    {
        using var reader = new StreamReader(Open("payload.id", "This copy of Local Whiteboard is incomplete (payload.id is missing)."));
        return reader.ReadToEnd();
    }

    private static Stream Open(string name, string whenMissing) =>
        typeof(Payload).Assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException(whenMissing);
}
