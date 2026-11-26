using System.Globalization;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace LocalWhiteboard.Launcher;

/// <summary>
/// The launcher's lines in the app's log, <c>diagnostics.txt</c> (ADR 0010): its steps at Debug, the failures it carries on
/// from at Warning, and the one that stops the app from starting at Error. They are written as the app writes its own: in
/// the same format, with shared writes, warnings and errors always, and the rest only with <c>LOCAL_WHITEBOARD_DIAG=1</c>.
/// </summary>
internal static class LauncherLog
{
    /// <summary>The environment variable that turns on the debug lines, as it does for the app.</summary>
    private const string SwitchVariable = "LOCAL_WHITEBOARD_DIAG";

    /// <summary>The app's line format (<c>App/Platform/AppLog</c>).</summary>
    private const string LineTemplate = "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}";

    /// <summary>Opens the log, adding to what is in it. A log that cannot be opened gives a logger that writes nothing.</summary>
    /// <param name="path">The log's full path.</param>
    /// <param name="readVariable">Reads an environment variable, or gives null when it is not set: <c>LOCAL_WHITEBOARD_DIAG</c>.</param>
    /// <returns>The logger, which the launcher disposes as it exits.</returns>
    public static Logger Open(string path, Func<string, string?> readVariable)
    {
        try
        {
            return new LoggerConfiguration()
                .MinimumLevel.Is(readVariable(SwitchVariable) == "1" ? LogEventLevel.Verbose : LogEventLevel.Warning)
                .WriteTo.File(path, outputTemplate: LineTemplate, shared: true, formatProvider: CultureInfo.InvariantCulture)
                .CreateLogger();
        }
#pragma warning disable CA1031 // A log that cannot be opened must never stop the app from starting; the launch goes on without one (ADR 0010).
        catch (Exception)
#pragma warning restore CA1031
        {
            return new LoggerConfiguration().CreateLogger();
        }
    }
}
