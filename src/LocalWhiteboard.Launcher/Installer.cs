using System.Diagnostics;
using System.IO.Compression;
using Serilog;

namespace LocalWhiteboard.Launcher;

/// <summary>
/// Unpacks this build of the app, and removes the folders of older builds. What it does is logged at Debug, and the
/// failures it carries on from at Warning (ADR 0010).
/// </summary>
internal static class Installer
{
    /// <summary>
    /// Unpacks this build unless its folder is complete. Two launches at once take turns, and the second finds the work
    /// done.
    /// </summary>
    /// <param name="layout">Where this build goes.</param>
    /// <param name="openZip">Opens the zip that holds the app; it is opened only when the build needs unpacking.</param>
    /// <param name="log">The log.</param>
    public static void EnsureUnpacked(InstallLayout layout, Func<Stream> openZip, ILogger log)
    {
        log = log.ForContext(typeof(Installer));
        if (File.Exists(layout.CompleteMarker))
        {
            LogAlreadyUnpacked(layout, log);
            return;
        }

        using var mutex = new Mutex(initiallyOwned: false, layout.UnpackMutexName);
        WaitFor(mutex, log);
        try
        {
            UnpackUnlessDone(layout, openZip, log);
        }
        finally
        {
            mutex.ReleaseMutex();
        }
    }

    /// <summary>
    /// Deletes the folders of older builds, but never one that is still running: deleting it would remove the files that
    /// are not locked and could break it later. Anything in use or locked is left for a later launch.
    /// </summary>
    /// <param name="layout">This build, which is kept.</param>
    /// <param name="log">The log, which says what was removed and what was kept, and why.</param>
    public static void RemoveOtherVersions(InstallLayout layout, ILogger log)
    {
        log = log.ForContext(typeof(Installer));
        if (Directory.Exists(layout.Root) == false)
        {
            return;
        }

        try
        {
            foreach (var folder in Directory.EnumerateDirectories(layout.Root).Where(layout.IsOtherVersion))
            {
                RemoveUnlessRunning(folder, log);
            }
        }
#pragma warning disable CA1031 // Removing old builds is housekeeping; it must never stop the app from starting.
        catch (Exception failure)
#pragma warning restore CA1031
        {
            log.Warning(failure, "The old versions in {Root} could not be looked through", layout.Root);
        }
    }

    /// <summary>
    /// Whether any copy of the app is running from any build's folder, so that it may still be writing to the log. A copy that
    /// cannot be read counts as running.
    /// </summary>
    /// <param name="root">The folder every build is unpacked under; see <see cref="InstallLayout.RootIn"/>.</param>
    /// <param name="log">Where a copy that cannot be read is logged.</param>
    /// <returns>True when a copy is running.</returns>
    public static bool AnyCopyRunning(string root, ILogger log) => IsInUse(root, log.ForContext(typeof(Installer)));

    /// <summary>Waits for the unpack mutex. One left by a launch that died mid-unpack is taken over, and its partial folder is discarded.</summary>
    private static void WaitFor(Mutex mutex, ILogger log)
    {
        try
        {
            _ = mutex.WaitOne();
        }
        catch (AbandonedMutexException failure)
        {
            log.Warning(failure, "A launch that stopped while unpacking left the unpack lock behind; this launch takes it over and unpacks again");
        }
    }

    private static void UnpackUnlessDone(InstallLayout layout, Func<Stream> openZip, ILogger log)
    {
        if (File.Exists(layout.CompleteMarker))
        {
            LogAlreadyUnpacked(layout, log);
            return;
        }

        _ = Directory.CreateDirectory(layout.Root);
        DeleteIfPresent(layout.PartialFolder);
        using (var zip = new ZipArchive(openZip(), ZipArchiveMode.Read))
        {
            zip.ExtractToDirectory(layout.PartialFolder);
        }

        File.WriteAllText(layout.PartialCompleteMarker, Path.GetFileName(layout.Folder));
        DeleteIfPresent(layout.Folder);
        Directory.Move(layout.PartialFolder, layout.Folder);
        log.Debug("Unpacked this build into {Folder}", layout.Folder);
    }

    private static void LogAlreadyUnpacked(InstallLayout layout, ILogger log) => log.Debug("This build is already unpacked in {Folder}", layout.Folder);

    private static void DeleteIfPresent(string folder)
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static void RemoveUnlessRunning(string folder, ILogger log)
    {
        if (IsInUse(folder, log))
        {
            log.Debug("Kept the old version in {Folder}: a copy of the app is running from it", folder);
            return;
        }

        TryDelete(folder, log);
    }

    /// <summary>Deletes a folder, unless something holds it; then a later launch tries again.</summary>
    private static void TryDelete(string folder, ILogger log)
    {
        try
        {
            Directory.Delete(folder, recursive: true);
            log.Debug("Removed the old version in {Folder}", folder);
        }
#pragma warning disable CA1031 // Whatever stops one folder from going, the others are still tried.
        catch (Exception failure)
#pragma warning restore CA1031
        {
            log.Warning(failure, "Kept the old version in {Folder}: it could not be deleted, so a later launch tries again", folder);
        }
    }

    private static bool IsInUse(string folder, ILogger log) =>
        Process.GetProcessesByName(InstallLayout.AppProcessName).Any(process => RunsFrom(process, folder, log));

    private static bool RunsFrom(Process process, string folder, ILogger log)
    {
        using (process)
        {
            try
            {
                return InstallLayout.IsInside(process.MainModule?.FileName, folder);
            }
#pragma warning disable CA1031 // When a process cannot be read, it is taken to be in use rather than risk breaking it.
            catch (Exception failure)
#pragma warning restore CA1031
            {
                log.Warning(failure, "A running copy of the app (process {ProcessId}) could not be read, so it is taken to be running from {Folder}", process.Id, folder);
                return true;
            }
        }
    }
}
