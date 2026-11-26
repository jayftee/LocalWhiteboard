using Microsoft.Extensions.Logging;

namespace LocalWhiteboard.Persistence;

/// <summary>
/// What Persistence writes to the log (ADR 0010): the failures it drops so that they never stop the app, at Warning.
/// </summary>
internal static partial class PersistenceLog
{
    /// <summary>The autosave was there but could not be read, so the app starts on a new board.</summary>
    /// <param name="log">The log.</param>
    /// <param name="path">The autosave's path.</param>
    /// <param name="failure">Why it could not be read.</param>
    [LoggerMessage(Level = LogLevel.Warning, Message = "The autosave could not be read, so a new board was started: {Path}")]
    public static partial void AutosaveNotRead(this ILogger log, string path, Exception failure);

    /// <summary>The previous session's autosave could not be kept before a file opened at startup took its place.</summary>
    /// <param name="log">The log.</param>
    /// <param name="path">Where the copy was to go.</param>
    /// <param name="failure">Why it could not be copied.</param>
    [LoggerMessage(Level = LogLevel.Warning, Message = "The autosave could not be backed up to {Path}")]
    public static partial void AutosaveNotBackedUp(this ILogger log, string path, Exception failure);

    /// <summary>The autosave could not be removed after the person chose to throw their changes away.</summary>
    /// <param name="log">The log.</param>
    /// <param name="path">The autosave's path.</param>
    /// <param name="failure">Why it could not be removed.</param>
    [LoggerMessage(Level = LogLevel.Warning, Message = "The autosave could not be discarded: {Path}")]
    public static partial void AutosaveNotDiscarded(this ILogger log, string path, Exception failure);

    /// <summary>My Whiteboards could not be created, so Documents is suggested instead.</summary>
    /// <param name="log">The log.</param>
    /// <param name="folder">My Whiteboards.</param>
    /// <param name="fallback">Documents, which is used instead.</param>
    /// <param name="failure">Why it could not be created.</param>
    [LoggerMessage(Level = LogLevel.Warning, Message = "My Whiteboards could not be created at {Folder}, so {Fallback} is used instead")]
    public static partial void MyWhiteboardsNotCreated(this ILogger log, string folder, string fallback, Exception failure);
}
