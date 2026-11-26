using System.IO.Compression;
using LocalWhiteboard.Launcher.Tests.Support;
using Serilog.Events;

namespace LocalWhiteboard.Launcher.Tests;

/// <summary>
/// A build is unpacked once, into a partial folder that is renamed into place with a marker inside, so a half-finished
/// unpack is never started. Later launches find it complete. The folders of other builds are removed when no copy runs from
/// them; this build's folder and its partial unpack are kept. Each step is logged at Debug, and each failure
/// carried on from as a warning (ADR 0010).
/// </summary>
public sealed class InstallerTests : IDisposable
{
    private readonly string _localAppData = Path.Combine(Path.GetTempPath(), "LocalWhiteboard.Launcher.Tests", Guid.NewGuid().ToString("N"));
    private readonly InstallLayout _layout;
    private readonly LogCollector _logs = new();

    public InstallerTests() => _layout = new InstallLayout(_localAppData, Guid.NewGuid().ToString("N")[..16]);

    public void Dispose()
    {
        _logs.Dispose();
        if (Directory.Exists(_localAppData))
        {
            Directory.Delete(_localAppData, recursive: true);
        }
    }

    [Fact]
    public void The_first_launch_unpacks_the_app_into_its_folder_and_marks_it_complete()
    {
        Installer.EnsureUnpacked(_layout, () => Zip(("LocalWhiteboard.exe", "app"), (@"Assets\app.ico", "icon")), _logs.Log);

        Assert.Equal("app", File.ReadAllText(_layout.AppExe));
        Assert.Equal("icon", File.ReadAllText(Path.Combine(_layout.Folder, "Assets", "app.ico")));
        Assert.True(File.Exists(_layout.CompleteMarker));
        Assert.False(Directory.Exists(_layout.PartialFolder));
    }

    [Fact]
    public void A_complete_folder_is_not_unpacked_again()
    {
        Installer.EnsureUnpacked(_layout, () => Zip(("LocalWhiteboard.exe", "first")), _logs.Log);

        Installer.EnsureUnpacked(_layout, () => throw new InvalidOperationException("The payload was opened again."), _logs.Log);

        Assert.Equal("first", File.ReadAllText(_layout.AppExe));
    }

    [Fact]
    public void What_an_interrupted_unpack_left_behind_is_replaced()
    {
        WriteFile(Path.Combine(_layout.PartialFolder, "stale.txt"));
        WriteFile(Path.Combine(_layout.Folder, "half-copied.txt"));

        Installer.EnsureUnpacked(_layout, () => Zip(("LocalWhiteboard.exe", "app")), _logs.Log);

        Assert.Equal(["LocalWhiteboard.exe", ".complete"], Directory.EnumerateFiles(_layout.Folder).Select(Path.GetFileName).Order(StringComparer.Ordinal).Reverse());
        Assert.False(Directory.Exists(_layout.PartialFolder));
    }

    [Fact]
    public void The_folders_of_other_builds_are_removed_and_this_builds_are_kept()
    {
        var otherBuild = Path.Combine(_layout.Root, "0f1e2d3c4b5a6978");
        WriteFile(Path.Combine(otherBuild, "LocalWhiteboard.exe"));
        WriteFile(Path.Combine(_layout.Folder, "LocalWhiteboard.exe"));
        WriteFile(Path.Combine(_layout.PartialFolder, "LocalWhiteboard.exe"));

        Installer.RemoveOtherVersions(_layout, _logs.Log);

        Assert.False(Directory.Exists(otherBuild));
        Assert.True(Directory.Exists(_layout.Folder));
        Assert.True(Directory.Exists(_layout.PartialFolder));
    }

    [Fact]
    public void Removing_other_builds_when_none_was_ever_unpacked_does_nothing()
    {
        Installer.RemoveOtherVersions(_layout, _logs.Log);

        Assert.False(Directory.Exists(_layout.Root));
        Assert.Empty(_logs.Events);
    }

    [Fact]
    public void Unpacking_is_logged_at_Debug_with_the_build_s_folder()
    {
        Installer.EnsureUnpacked(_layout, () => Zip(("LocalWhiteboard.exe", "app")), _logs.Log);

        var unpacked = _logs.Single(LogEventLevel.Debug, "Unpacked this build into ");
        Assert.Equal(_layout.Folder, LogCollector.Value(unpacked, "Folder"));
        Assert.Equal("LocalWhiteboard.Launcher.Installer", LogCollector.Value(unpacked, "SourceContext"));
    }

    [Fact]
    public void Finding_the_build_already_unpacked_is_logged_at_Debug()
    {
        Installer.EnsureUnpacked(_layout, () => Zip(("LocalWhiteboard.exe", "app")), _logs.Log);

        Installer.EnsureUnpacked(_layout, () => throw new InvalidOperationException("The payload was opened again."), _logs.Log);

        Assert.Equal(_layout.Folder, LogCollector.Value(_logs.Single(LogEventLevel.Debug, "This build is already unpacked in "), "Folder"));
    }

    [Fact]
    public void Taking_over_the_unpack_lock_from_a_launch_that_stopped_is_logged_as_a_warning()
    {
        Mutex? abandoned = null;
        var stoppedLaunch = new Thread(() => abandoned = new Mutex(initiallyOwned: true, _layout.UnpackMutexName));
        stoppedLaunch.Start();
        stoppedLaunch.Join();

        try
        {
            Installer.EnsureUnpacked(_layout, () => Zip(("LocalWhiteboard.exe", "app")), _logs.Log);
        }
        finally
        {
            abandoned?.Dispose();
        }

        Assert.IsType<AbandonedMutexException>(_logs.Single(LogEventLevel.Warning, "A launch that stopped while unpacking").Exception);
        Assert.True(File.Exists(_layout.CompleteMarker));
    }

    [Fact]
    public void Each_old_version_removed_is_logged_at_Debug()
    {
        var otherBuild = Path.Combine(_layout.Root, "0f1e2d3c4b5a6978");
        WriteFile(Path.Combine(otherBuild, "LocalWhiteboard.exe"));

        Installer.RemoveOtherVersions(_layout, _logs.Log);

        Assert.Equal(otherBuild, LogCollector.Value(_logs.Single(LogEventLevel.Debug, "Removed the old version in "), "Folder"));
    }

    [Fact]
    public void An_old_version_that_cannot_be_deleted_is_kept_and_logged_as_a_warning_with_the_reason()
    {
        var otherBuild = Path.Combine(_layout.Root, "0f1e2d3c4b5a6978");
        WriteFile(Path.Combine(otherBuild, "LocalWhiteboard.exe"));

        using (new FileStream(Path.Combine(otherBuild, "LocalWhiteboard.exe"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Installer.RemoveOtherVersions(_layout, _logs.Log);
        }

        var warning = _logs.Single(LogEventLevel.Warning, "Kept the old version in ");
        Assert.Equal(otherBuild, LogCollector.Value(warning, "Folder"));
        Assert.NotNull(warning.Exception);
        Assert.True(Directory.Exists(otherBuild));
    }

    private static MemoryStream Zip(params (string Name, string Text)[] entries)
    {
        var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, text) in entries)
            {
                using var writer = new StreamWriter(zip.CreateEntry(name.Replace('\\', '/')).Open());
                writer.Write(text);
            }
        }

        stream.Position = 0;
        return stream;
    }

    private static void WriteFile(string path)
    {
        _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "left over");
    }
}
