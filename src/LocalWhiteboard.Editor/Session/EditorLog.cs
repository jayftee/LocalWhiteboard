using Microsoft.Extensions.Logging;

namespace LocalWhiteboard.Editor.Session;

/// <summary>
/// What the Editor writes to the log (ADR 0010): how long the file flows took and how much they handled, at Debug, and every
/// failure the person is told about, at Warning or Error. A failure dropped so as not to interrupt the person is a Warning.
/// </summary>
internal static partial class EditorLog
{
    /// <summary>A board file was read and parsed, whether or not it is then opened.</summary>
    /// <param name="log">The log.</param>
    /// <param name="file">The file's name.</param>
    /// <param name="bytes">The file's size.</param>
    /// <param name="objects">How many objects were read.</param>
    /// <param name="points">How many pen points they have.</param>
    /// <param name="skipped">How many damaged objects were left out.</param>
    /// <param name="readMs">How long reading the file took.</param>
    /// <param name="parseMs">How long parsing it took.</param>
    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Read {File}: {Bytes} bytes, {Objects} objects, {Points} points, {Skipped} damaged objects left out; " +
            "read in {ReadMs:F1} ms, parsed in {ParseMs:F1} ms")]
    public static partial void Read(this ILogger log, string file, long bytes, int objects, long points, int skipped, double readMs, double parseMs);

    /// <summary>The board was saved to a file.</summary>
    /// <param name="log">The log.</param>
    /// <param name="file">The file's name.</param>
    /// <param name="bytes">The file's size.</param>
    /// <param name="milliseconds">How long writing it took.</param>
    [LoggerMessage(Level = LogLevel.Debug, Message = "Saved {File}: {Bytes} bytes in {Milliseconds:F1} ms")]
    public static partial void Saved(this ILogger log, string file, long bytes, double milliseconds);

    /// <summary>The autosave was written.</summary>
    /// <param name="log">The log.</param>
    /// <param name="bytes">The autosave's size.</param>
    /// <param name="milliseconds">How long writing it took.</param>
    [LoggerMessage(Level = LogLevel.Debug, Message = "Autosaved: {Bytes} bytes in {Milliseconds:F1} ms")]
    public static partial void Autosaved(this ILogger log, long bytes, double milliseconds);

    /// <summary>The board was exported as a PNG picture.</summary>
    /// <param name="log">The log.</param>
    /// <param name="file">The picture's file name.</param>
    /// <param name="width">The picture's width, in pixels.</param>
    /// <param name="height">The picture's height, in pixels.</param>
    /// <param name="bytes">The file's size.</param>
    /// <param name="milliseconds">How long drawing and writing it took.</param>
    [LoggerMessage(Level = LogLevel.Debug, Message = "Exported {File}: {Width} × {Height} px, {Bytes} bytes in {Milliseconds:F1} ms")]
    public static partial void Exported(this ILogger log, string file, int width, int height, long bytes, double milliseconds);

    /// <summary>An autosave could not be written. It is dropped, and the next change writes it again.</summary>
    /// <param name="log">The log.</param>
    /// <param name="failure">Why it could not be written.</param>
    [LoggerMessage(Level = LogLevel.Warning, Message = "The autosave could not be written")]
    public static partial void AutosaveNotWritten(this ILogger log, Exception failure);

    /// <summary>"Don't save" stopped waiting for an autosave write still running, which may yet bring the autosave back.</summary>
    /// <param name="log">The log.</param>
    /// <param name="seconds">How long it waited.</param>
    /// <param name="failure">The wait's timeout.</param>
    [LoggerMessage(Level = LogLevel.Warning, Message = "The autosave was discarded without waiting for a write still running after {Seconds} s")]
    public static partial void DiscardedWithoutWaiting(this ILogger log, double seconds, Exception failure);

    /// <summary>A copy's marker could not be put on the system clipboard; the copy inside the app still works.</summary>
    /// <param name="log">The log.</param>
    /// <param name="failure">Why the clipboard refused it, such as another app holding it.</param>
    [LoggerMessage(Level = LogLevel.Warning, Message = "The copy could not be put on the system clipboard; it is kept inside the app")]
    public static partial void CopyNotOnClipboard(this ILogger log, Exception failure);

    /// <summary>Something failed, and the person was told so in the same words.</summary>
    /// <param name="log">The log.</param>
    /// <param name="level">Error for a failure shown as an error; Warning for one shown as a lesser notice.</param>
    /// <param name="notice">What the person was told.</param>
    /// <param name="failure">The exception, when there was one.</param>
    [LoggerMessage(Message = "{Notice}")]
    public static partial void Failed(this ILogger log, LogLevel level, string notice, Exception? failure);
}
