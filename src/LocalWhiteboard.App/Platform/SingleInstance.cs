using System.IO.Pipes;
using System.Text;
using LocalWhiteboard.Editor.Startup;
using Microsoft.Extensions.Logging;

namespace LocalWhiteboard.App.Platform;

/// <summary>
/// Keeps one copy of the app per data folder, so two copies never share one autosave and overwrite each other's work. A later
/// launch hands its board file (or nothing) to the copy that is running, and exits.
/// </summary>
internal sealed class SingleInstance : IDisposable
{
    private const int ForwardAttempts = 10;
    private const int ConnectTimeoutMs = 500;
    private const int ForwardRetryDelayMs = 200;
    private const int ListenRetryDelayMs = 200;
    private static readonly UTF8Encoding _utf8 = new(encoderShouldEmitUTF8Identifier: false);

    private readonly Mutex _mutex;
    private readonly string _pipeName;

    private SingleInstance(Mutex mutex, string pipeName)
    {
        _mutex = mutex;
        _pipeName = pipeName;
    }

    /// <summary>Gets a value indicating whether no other copy using the same data folder is running.</summary>
    public bool IsFirst { get; private init; }

    /// <summary>Takes this copy's place: the first copy for its data folder, or a later one.</summary>
    /// <param name="dataFolder">The folder that holds the autosave. Copies with the same folder are the same app.</param>
    /// <returns>The place, which the first copy holds for as long as it runs.</returns>
    public static SingleInstance Acquire(string dataFolder)
    {
        var names = InstanceNames.For(dataFolder);
        var mutex = new Mutex(initiallyOwned: true, names.Mutex, out var created);
        return new SingleInstance(mutex, names.Pipe) { IsFirst = created };
    }

    /// <summary>When another copy is running, tells it to come to the front, and to open a board if one is given.</summary>
    /// <param name="boardPath">The board file to open, or null.</param>
    /// <param name="log">Where a hand-over that failed every try is logged.</param>
    /// <returns>True when the other copy took the launch, so this copy should exit.</returns>
    public bool HandedToRunningCopy(string? boardPath, ILogger log) => IsFirst == false && TryForward(boardPath, log);

    /// <summary>Listens for later launches, for as long as the app runs.</summary>
    /// <param name="onLaunch">Takes each later launch's board file, or null; it runs on a background thread.</param>
    /// <param name="log">Where a launch that could not be received is logged; the same failure again is not, until one is received.</param>
    public void Listen(Action<string?> onLaunch, ILogger log)
    {
        var thread = new Thread(() => ListenForever(onLaunch, log)) { IsBackground = true, Name = "Local Whiteboard: later launches" };
        thread.Start();
    }

    /// <summary>Lets the next copy be the first.</summary>
    public void Dispose() => _mutex.Dispose();

    /// <summary>Logs a launch that could not be received, unless it failed as the last one did, so a pipe that keeps failing does not fill the log.</summary>
    /// <returns>The failure's type and message, to compare the next one with.</returns>
    private static string LogUnlessRepeated(ILogger log, Exception failure, string? lastDescription)
    {
        var description = failure.GetType().FullName + ": " + failure.Message;
        if (description != lastDescription)
        {
            log.LaunchNotReceived(failure);
        }

        return description;
    }

    private bool TryForward(string? boardPath, ILogger log)
    {
        Exception? lastFailure = null;
        for (var attempt = 0; attempt < ForwardAttempts; attempt++)
        {
            lastFailure = TryForwardOnce(boardPath);
            if (lastFailure is null)
            {
                return true;
            }

            Thread.Sleep(ForwardRetryDelayMs);
        }

        log.HandOverFailed(ForwardAttempts, lastFailure!);
        return false;
    }

    /// <summary>Hands the launch over once.</summary>
    /// <returns>Null when the running copy took it; otherwise why it did not.</returns>
    private Exception? TryForwardOnce(string? boardPath)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", _pipeName, PipeDirection.Out);
            client.Connect(ConnectTimeoutMs);
            using var writer = new StreamWriter(client, _utf8);
            writer.Write(boardPath ?? string.Empty);
            writer.Flush();
            return null;
        }
        catch (Exception ex) when (ex is TimeoutException or IOException)
        {
            return ex;
        }
    }

    private void ListenForever(Action<string?> onLaunch, ILogger log)
    {
        string? lastDescription = null;
        while (true)
        {
            try
            {
                ReceiveOne(onLaunch);
                lastDescription = null;
            }
#pragma warning disable CA1031 // A later launch that hangs up early, or a pipe that cannot be made yet, must not end the app; it waits for the next.
            catch (Exception failure)
#pragma warning restore CA1031
            {
                lastDescription = LogUnlessRepeated(log, failure, lastDescription);
                Thread.Sleep(ListenRetryDelayMs);
            }
        }
    }

    private void ReceiveOne(Action<string?> onLaunch)
    {
        using var server = new NamedPipeServerStream(_pipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.None);
        server.WaitForConnection();
        using var reader = new StreamReader(server, _utf8);
        var text = reader.ReadToEnd().Trim();
        onLaunch(text.Length == 0 ? null : text);
    }
}
