using Microsoft.Extensions.Logging;

namespace LocalWhiteboard.App.Platform;

/// <summary>
/// What the App writes to the log (ADR 0010): the startup line, frame timing, and the failures it drops so that they never
/// interrupt the person, at Warning.
/// </summary>
internal static partial class AppLogLines
{
    /// <summary>The app started: which build, where its data is, and how it was started.</summary>
    /// <param name="log">The log.</param>
    /// <param name="build">The build's version line.</param>
    /// <param name="dataFolder">The data folder.</param>
    /// <param name="startedByLauncher">Whether the launcher started it.</param>
    [LoggerMessage(Level = LogLevel.Information, Message = "Local Whiteboard started. {Build}; data folder {DataFolder}; started by the launcher: {StartedByLauncher}")]
    public static partial void Started(this ILogger log, string build, string dataFolder, bool startedByLauncher);

    /// <summary>A second's worth of frames.</summary>
    /// <param name="log">The log.</param>
    /// <param name="frames">How many frames were drawn.</param>
    /// <param name="averageMs">How long a frame took on average.</param>
    /// <param name="slowestMs">How long the slowest frame took.</param>
    /// <param name="drawn">How many objects the last frame drew.</param>
    /// <param name="total">How many objects it showed in all.</param>
    /// <param name="zoom">Its zoom.</param>
    /// <param name="memory">The managed memory and the working set, in megabytes.</param>
    [LoggerMessage(
        Level = LogLevel.Trace,
        Message = "frames={Frames} avg={AverageMs:F1} ms max={SlowestMs:F1} ms drawn={Drawn:N0}/{Total:N0} zoom={Zoom:F2} memory={Memory}")]
    public static partial void Frames(this ILogger log, int frames, double averageMs, double slowestMs, int drawn, int total, float zoom, string memory);

    /// <summary>A copied picture could not be handed to Windows, so it stays on the clipboard only while the app runs.</summary>
    /// <param name="log">The log.</param>
    /// <param name="failure">Why it could not be handed over.</param>
    [LoggerMessage(Level = LogLevel.Warning, Message = "The copied picture could not be flushed to the clipboard; it lasts only while the app runs")]
    public static partial void ClipboardNotFlushed(this ILogger log, Exception failure);

    /// <summary>A later launch could not hand its board to the running copy, so it opens a window of its own.</summary>
    /// <param name="log">The log.</param>
    /// <param name="attempts">How many times it tried.</param>
    /// <param name="failure">Why the last try failed.</param>
    [LoggerMessage(Level = LogLevel.Warning, Message = "The launch could not be handed to the running copy after {Attempts} tries")]
    public static partial void HandOverFailed(this ILogger log, int attempts, Exception failure);

    /// <summary>Listening for a later launch failed; the running copy listens again.</summary>
    /// <param name="log">The log.</param>
    /// <param name="failure">Why it failed.</param>
    [LoggerMessage(Level = LogLevel.Warning, Message = "A later launch could not be received; listening again")]
    public static partial void LaunchNotReceived(this ILogger log, Exception failure);

    /// <summary>Part of the app's taskbar identity could not be set, so its pin behaves as any plain app's.</summary>
    /// <param name="log">The log.</param>
    /// <param name="part">Which part: the process's AppUserModelID, or the window's identity and relaunch properties.</param>
    /// <param name="failure">Why it could not be set.</param>
    [LoggerMessage(Level = LogLevel.Warning, Message = "The taskbar identity could not be set: {Part}")]
    public static partial void ShellIdentityNotSet(this ILogger log, string part, Exception failure);

    /// <summary>The items dropped on the window could not be read; the person is told the drop failed.</summary>
    /// <param name="log">The log.</param>
    /// <param name="failure">Why they could not be read.</param>
    [LoggerMessage(Level = LogLevel.Warning, Message = "Drop failed: the dropped items could not be read")]
    public static partial void DropNotRead(this ILogger log, Exception failure);
}
