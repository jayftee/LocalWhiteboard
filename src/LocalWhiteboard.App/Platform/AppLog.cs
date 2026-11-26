using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Serilog;
using Serilog.Events;
using Serilog.Extensions.Logging;

namespace LocalWhiteboard.App.Platform;

/// <summary>
/// The app's log (ADR 0010): <c>diagnostics.txt</c> in the data folder, holding one session. Warnings and errors are always
/// written; with <c>LOCAL_WHITEBOARD_DIAG=1</c>, the startup line, timings and frame timing too. The launcher empties the
/// file when a session starts; an app started without it empties it itself when it is the first copy. Every copy adds to it
/// with shared writes.
/// </summary>
internal static class AppLog
{
    /// <summary>The environment variable that turns on the debug and trace lines.</summary>
    private const string SwitchVariable = "LOCAL_WHITEBOARD_DIAG";

    private const string LauncherVariable = "LOCAL_WHITEBOARD_LAUNCHER";
    private const string FileName = "diagnostics.txt";
    private const string LineTemplate = "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}";

    private static readonly Dictionary<bool, LogEventLevel> _lowestLevels = new() { [true] = LogEventLevel.Verbose, [false] = LogEventLevel.Warning };

    /// <summary>Gets a value indicating whether the launcher started this copy, and so has already emptied the log.</summary>
    private static bool StartedByLauncher => Environment.GetEnvironmentVariable(LauncherVariable) is { Length: > 0 };

    /// <summary>Gets a value indicating whether the debug and trace lines are written.</summary>
    private static bool DebugLinesOn => Environment.GetEnvironmentVariable(SwitchVariable) == "1";

    /// <summary>
    /// Opens the log for this copy of the app, and writes the startup line. The first copy started without the launcher
    /// empties the log first, as the launcher would have.
    /// </summary>
    /// <param name="dataFolder">The data folder, which the log goes into.</param>
    /// <param name="instance">This copy's place: the first copy for its data folder, or a later one.</param>
    /// <returns>The loggers; ones that write nothing when the log cannot be opened.</returns>
    public static ILoggerFactory Open(string dataFolder, SingleInstance instance)
    {
        var path = Path.Combine(dataFolder, FileName);
        if (instance.IsFirst && StartedByLauncher == false)
        {
            Empty(path);
        }

        var logs = TryOpen(path);
        LogStart(logs, dataFolder);
        return logs;
    }

    private static void LogStart(ILoggerFactory logs, string dataFolder)
    {
        var build = ThisBuild.VersionLine(CultureInfo.InvariantCulture);
        var startedByLauncher = StartedByLauncher;
        logs.CreateLogger(typeof(AppLog).FullName!).Started(build, dataFolder, startedByLauncher);
    }

    private static ILoggerFactory TryOpen(string path)
    {
        try
        {
            var logger = new LoggerConfiguration()
                .MinimumLevel.Is(_lowestLevels[DebugLinesOn])
                .WriteTo.File(path, outputTemplate: LineTemplate, shared: true, formatProvider: CultureInfo.InvariantCulture)
                .CreateLogger();
            return new SerilogLoggerFactory(logger, dispose: true);
        }
#pragma warning disable CA1031 // A log that cannot be opened must never stop the app; it runs without one (ADR 0010).
        catch (Exception)
#pragma warning restore CA1031
        {
            return NullLoggerFactory.Instance;
        }
    }

    private static void Empty(string path)
    {
        try
        {
            File.WriteAllText(path, string.Empty);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return;
        }
    }
}
