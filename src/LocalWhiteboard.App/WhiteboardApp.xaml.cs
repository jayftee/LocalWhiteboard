using LocalWhiteboard.App.Platform;
using LocalWhiteboard.Editor.Startup;
using LocalWhiteboard.Persistence;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;

namespace LocalWhiteboard.App;

/// <summary>
/// The application. One copy runs per data folder: a later launch hands its board to that copy and exits. The first copy
/// starts the whiteboard window, on the board named on the command line or on the last autosave.
/// </summary>
public partial class WhiteboardApp : Application
{
    private MainWindow? _window;
    private SingleInstance? _singleInstance;

    /// <summary>Initializes a new instance of the <see cref="WhiteboardApp"/> class.</summary>
    public WhiteboardApp() => InitializeComponent();

    /// <inheritdoc/>
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var board = LaunchArguments.BoardToOpen(Environment.GetCommandLineArgs().Skip(1), File.Exists);
        var folders = DataFolders.ForThisUser();
        _singleInstance = SingleInstance.Acquire(folders.AutosaveFolder);
        var logs = AppLog.Open(folders.AutosaveFolder, _singleInstance);
        var instanceLog = logs.CreateLogger<SingleInstance>();
        if (_singleInstance.HandedToRunningCopy(board, instanceLog))
        {
            logs.Dispose();
            Environment.Exit(0);
        }

        ShellIdentity.ApplyToProcess(logs.CreateLogger(typeof(ShellIdentity).FullName!));
        var window = new MainWindow(folders, board, logs);
        _window = window;
        window.Activate();
        if (_singleInstance.IsFirst)
        {
            _singleInstance.Listen(path => window.DispatcherQueue.TryEnqueue(() => window.BringToFront(path)), instanceLog);
        }
    }
}
