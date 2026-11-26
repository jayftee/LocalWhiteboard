using System.Diagnostics;
using System.Globalization;
using LocalWhiteboard.Persistence.Tests.Support;

namespace LocalWhiteboard.Persistence.Tests;

/// <summary>
/// The promise that matters most: if the program is killed in the middle of a save, the board file on disk is still
/// the old complete one (or, for a first save, absent), never half of the new one. This runs a real second process
/// that begins a save and ends itself without any cleanup.
/// A power cut cannot be reproduced from a test, so what happens to data still in the disk's own cache is not covered here.
/// </summary>
public sealed class AtomicFileCrashTests : IDisposable
{
    private readonly TempFolder _folder = new();

    private string Target => _folder.File("board.localwhiteboard");

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void A_process_killed_halfway_through_a_save_really_dies_and_leaves_the_old_file_untouched()
    {
        File.WriteAllText(Target, "the old board");

        var exitCode = RunKilledSave(Target, megabytes: 30);

        Assert.NotEqual(0, exitCode);
        Assert.Equal("the old board", File.ReadAllText(Target));
    }

    [Fact]
    public void A_process_killed_halfway_through_a_first_save_leaves_no_board_file_at_all()
    {
        RunKilledSave(Target, megabytes: 30);

        Assert.False(File.Exists(Target));
    }

    [Fact]
    public void After_a_crash_the_next_save_works_and_replaces_the_stale_temporary_file()
    {
        File.WriteAllText(Target, "the old board");
        RunKilledSave(Target, megabytes: 5);
        Assert.True(File.Exists(Target + ".saving"), "the crash is expected to leave its half-written temporary file behind");

        AtomicFile.WriteAllText(Target, "the board after the crash");

        Assert.Equal("the board after the crash", File.ReadAllText(Target));
        Assert.False(File.Exists(Target + ".saving"));
    }

    /// <summary>
    /// Returns the exit code of the helper, which kills itself once it has written the given amount. It must have got as
    /// far as the point where it dies, or the test would mean nothing.
    /// </summary>
    private static int RunKilledSave(string path, int megabytes)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        start.ArgumentList.Add(FindCrashWriter());
        start.ArgumentList.Add(path);
        start.ArgumentList.Add(megabytes.ToString(CultureInfo.InvariantCulture));

        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEnd();
        process.StandardError.ReadToEnd();
        Assert.True(process.WaitForExit(60_000), "the helper did not finish");
        Assert.Contains("dying now", output, StringComparison.Ordinal);
        return process.ExitCode;
    }

    /// <summary>The helper is built next to the tests: ...\tests\LocalWhiteboard.CrashWriter\bin\{configuration}\{framework}.</summary>
    private static string FindCrashWriter()
    {
        var frameworkFolder = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        var configurationFolder = frameworkFolder.Parent!;
        var testsFolder = configurationFolder.Parent!.Parent!.Parent!;
        var helper = Path.Combine(testsFolder.FullName, "LocalWhiteboard.CrashWriter", "bin", configurationFolder.Name, frameworkFolder.Name, "LocalWhiteboard.CrashWriter.dll");
        Assert.True(File.Exists(helper), $"The crash helper was not built: {helper}");
        return helper;
    }
}
