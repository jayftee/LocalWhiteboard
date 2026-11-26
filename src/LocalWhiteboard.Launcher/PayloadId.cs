namespace LocalWhiteboard.Launcher;

/// <summary>The id the build stamps on its payload: the first 16 hex digits of the zip's SHA-256, in lower case.</summary>
internal static class PayloadId
{
    /// <summary>Reads the stamped id, which names this build's folder.</summary>
    /// <param name="stamped">The text of the embedded id file.</param>
    /// <returns>The id, without the space around it.</returns>
    public static string Parse(string stamped) => stamped.Trim();
}
