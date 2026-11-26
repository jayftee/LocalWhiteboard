using LocalWhiteboard.Editor.Ports;
using Microsoft.Extensions.Logging;

namespace LocalWhiteboard.Editor.Session;

/// <summary>Runs work whose failure the person is told about, as a notice, rather than one that ends the app (ADR 0009).</summary>
internal static class NoticeOnFailure
{
    /// <summary>
    /// Runs the work, and turns any failure into a notice that starts with the given words. The failure is also logged, with
    /// its exception: as an error when the notice is one, and as a warning otherwise (ADR 0010).
    /// </summary>
    /// <param name="notifier">Where the notice goes.</param>
    /// <param name="log">Where the failure is logged.</param>
    /// <param name="messagePrefix">What failed, such as "Paste failed: ", followed in the notice by the failure's own message.</param>
    /// <param name="severity">How much the failure matters.</param>
    /// <param name="work">The work.</param>
    /// <returns>A task that completes when the work has finished or failed.</returns>
    public static async Task RunAsync(INotifier notifier, ILogger log, string messagePrefix, NoticeSeverity severity, Func<Task> work)
    {
        try
        {
            await work();
        }
#pragma warning disable CA1031 // Clipboard, file, decoding and drawing failures come from outside the app; each becomes a notice (ADR 0009).
        catch (Exception failure)
#pragma warning restore CA1031
        {
            var notice = messagePrefix + failure.Message;
            var level = LevelOf(severity);
            log.Failed(level, notice, failure);
            notifier.Notify(notice, severity);
        }
    }

    /// <summary>How a failure shown with a notice of this severity is logged.</summary>
    /// <param name="severity">The notice's severity.</param>
    /// <returns>Error for an error notice, and Warning for any other.</returns>
    private static LogLevel LevelOf(NoticeSeverity severity) => severity == NoticeSeverity.Error ? LogLevel.Error : LogLevel.Warning;
}
