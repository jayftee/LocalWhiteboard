using System.Diagnostics;
using Serilog;
using Serilog.Core;

namespace LocalWhiteboard.Launcher;

/// <summary>
/// Starts Local Whiteboard from a single exe. The app is embedded in this file as a zip. The first run of a build unpacks it
/// into its own folder and starts it from there; later runs start it straight away. Each run also registers the file type,
/// so the association follows this exe if it is moved, and removes the folders of older builds that are not running. Each
/// step goes into the app's log (ADR 0010), after a run that starts the app has emptied it for the new session.
/// </summary>
internal static class Program
{
    private const string Caption = "Local Whiteboard";
    private const string LauncherVariable = "LOCAL_WHITEBOARD_LAUNCHER";

    private static string LocalAppData => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

    private static int Main(string[] args)
    {
        var command = LaunchCommandParser.From(args);
        using var log = OpenLog(command);
        try
        {
            return Execute(command, args, log);
        }
#pragma warning disable CA1031 // Whatever stops the app from starting is shown to the person.
        catch (Exception failure)
#pragma warning restore CA1031
        {
            log.ForContext(typeof(Program)).Error(failure, "Local Whiteboard could not start");
            Native.ShowError(Caption, "Local Whiteboard could not start.\n\n" + failure.Message);
            return 1;
        }
    }

    /// <summary>Opens the log. A run that starts the app first empties it for the new session, unless a copy is running.</summary>
    private static Logger OpenLog(LaunchCommand command)
    {
        var file = DiagnosticsFile.For(Environment.GetEnvironmentVariable, LocalAppData);
        var sessionStart = command == LaunchCommand.Run ? file.StartSession(() => Installer.AnyCopyRunning(InstallLayout.RootIn(LocalAppData), Logger.None)) : _ => { };
        var log = LauncherLog.Open(file.Path, Environment.GetEnvironmentVariable);
        sessionStart(log.ForContext<DiagnosticsFile>());
        return log;
    }

    private static int Execute(LaunchCommand command, string[] args, ILogger log) => command switch
    {
        LaunchCommand.Register => Register(log),
        LaunchCommand.Unregister => Unregister(),
        _ => Run(args, log),
    };

    private static int Run(string[] args, ILogger log)
    {
        var id = PayloadId.Parse(Payload.ReadId());
        log.ForContext(typeof(Program)).Debug("Launching build {PayloadId} from {Launcher}", id, Environment.ProcessPath);
        var layout = new InstallLayout(LocalAppData, id);
        Installer.EnsureUnpacked(layout, Payload.OpenZip, log);
        FileType.Register(log);
        StartApp(layout, args, log);
        Installer.RemoveOtherVersions(layout, log);
        return 0;
    }

    private static void StartApp(InstallLayout layout, string[] args, ILogger log)
    {
        var start = new ProcessStartInfo(layout.AppExe) { UseShellExecute = false, WorkingDirectory = layout.Folder };
        if (Environment.ProcessPath is { Length: > 0 } launcher)
        {
            start.Environment[LauncherVariable] = launcher;
        }

        foreach (var argument in AppArguments.For(args, File.Exists))
        {
            start.ArgumentList.Add(argument);
        }

        using var app = Process.Start(start);
        log.ForContext(typeof(Program)).Debug("Started {AppExe}", layout.AppExe);
    }

    private static int Register(ILogger log)
    {
        FileType.Register(log);
        Native.ShowInformation(Caption, $"Double-clicking a {FileTypeEntries.Extension} file now opens it in Local Whiteboard.");
        return 0;
    }

    private static int Unregister()
    {
        FileType.Unregister();
        Native.ShowInformation(Caption, $"Local Whiteboard files ({FileTypeEntries.Extension}) are no longer opened by Local Whiteboard.");
        return 0;
    }
}
