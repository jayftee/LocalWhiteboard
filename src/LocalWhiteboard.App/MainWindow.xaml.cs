using System.Runtime.InteropServices;
using LocalWhiteboard.App.Adapters;
using LocalWhiteboard.App.Editing;
using LocalWhiteboard.App.Input;
using LocalWhiteboard.App.Platform;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Properties;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Persistence;
using LocalWhiteboard.Rendering.Drawing;
using LocalWhiteboard.Rendering.Objects;
using LocalWhiteboard.Rendering.Pictures;
using LocalWhiteboard.Rendering.Scenes;
using LocalWhiteboard.Rendering.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Graphics.Canvas.UI;
using Microsoft.Graphics.Canvas.UI.Xaml;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.System;

namespace LocalWhiteboard.App;

/// <summary>
/// The whiteboard window. It only turns WinUI input into the session's input and applies what the session says to show
/// (ADR 0004): every decision is in the Editor.
/// </summary>
public sealed partial class MainWindow : Window, IDisposable
{
    private const int StartWidth = 1280;
    private const int StartHeight = 800;
    private readonly Dialogs _dialogs;
    private readonly WindowNotifier _notifier;
    private readonly SystemClipboard _clipboard;
    private readonly EditorSession _session;
    private readonly BoardRenderer _objects;
    private readonly SceneRenderer _scene;
    private readonly ILoggerFactory _logs;
    private readonly ILogger _log;

    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    /// <param name="folders">Where the autosave and the diagnostics go, and where boards are suggested to go.</param>
    /// <param name="boardToOpen">The board file to open, from the command line, or null to restore the autosave.</param>
    /// <param name="logs">Where the session and the frame timing are logged (ADR 0010); the window closes it last.</param>
    public MainWindow(DataFolders folders, string? boardToOpen, ILoggerFactory logs)
    {
        ArgumentNullException.ThrowIfNull(folders);
        ArgumentNullException.ThrowIfNull(logs);
        _logs = logs;
        _log = logs.CreateLogger<MainWindow>();
        InitializeComponent();
        AppWindow.Resize(new Windows.Graphics.SizeInt32(StartWidth, StartHeight));
        SetIcon();
        ShellIdentity.ApplyToWindow(WinRT.Interop.WindowNative.GetWindowHandle(this), logs.CreateLogger(typeof(ShellIdentity).FullName!));
        var clock = new DispatcherTimeProvider(DispatcherQueue);
        _clipboard = new SystemClipboard(logs.CreateLogger<SystemClipboard>());
        _dialogs = new Dialogs(RootGrid);
        _notifier = new WindowNotifier(Status, Notice, _dialogs, clock);
        _session = new EditorSession(new EditorPorts
        {
            Clock = clock,
            Notifier = _notifier,
            TextMeasurer = new Win2DTextMeasurer(),
            Clipboard = _clipboard,
            ImageDecoder = new Win2DImageDecoder(),
            PictureRenderer = new PngPictureRenderer(logs.CreateLogger<PngPictureRenderer>()),
            FileDialogs = new FilePickers(AppWindow.Id),
            Dialogs = _dialogs,
            Worker = TaskScheduler.Default,
            Folders = folders,
            Logs = logs,
        });
        _objects = new BoardRenderer(assetId => _session.Board.Assets.GetValueOrDefault(assetId), Canvas.Invalidate, logs.CreateLogger<BoardRenderer>());
        _scene = new SceneRenderer(_objects, FrameLog.WhenLogged(logs.CreateLogger<SceneRenderer>()));
        Attach();
        _ = _session.Document.StartAsync(boardToOpen);
    }

    /// <summary>
    /// A later launch handed this window its turn: it comes back from the taskbar, to the front, and opens the later launch's
    /// board, if it named one that exists.
    /// </summary>
    /// <param name="boardPath">The board file the later launch named, or null.</param>
    public void BringToFront(string? boardPath)
    {
        RestoreIfMinimised();
        Activate();
        if (boardPath is not null && Editor.Startup.LaunchArguments.BoardToOpen((string[])[boardPath], File.Exists) is { } board)
        {
            _ = _session.Document.OpenFileAsync(board);
        }
    }

    /// <summary>Stops the session's timers, lets go of the drawing resources, and closes the log last.</summary>
    public void Dispose()
    {
        _session.Dispose();
        _scene.Dispose();
        _notifier.Dispose();
        _clipboard.Dispose();
        _logs.Dispose();
    }

    private void SetIcon()
    {
        var icon = Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico");
        if (File.Exists(icon))
        {
            AppWindow.SetIcon(icon);
        }
    }

    private void Attach()
    {
        TopBar.Attach(_session, FocusCanvas, ShowAbout);
        ToolPanel.Attach(_session, FocusCanvas);
        ActionsPanel.Attach(_session.Commands, FocusCanvas);
        PropertiesPanel.Attach(_session.PanelCommands, FocusCanvas);
        _ = new EditBoxPresenter(EditBox, _session, FocusCanvas);
        _session.RedrawNeeded += (_, _) => Canvas.Invalidate();
        _session.PanelStateChanged += (_, change) => Apply(change.State);
        _session.CursorChanged += (_, _) => CanvasHost.Use(_session.Cursor);
        RootGrid.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler(Root_KeyDown), handledEventsToo: true);
        RootGrid.AddHandler(UIElement.KeyUpEvent, new KeyEventHandler(Root_KeyUp), handledEventsToo: true);
        AppWindow.Closing += (_, closing) => Window_Closing(closing);
        Closed += (_, _) => CloseSession();
        Apply(_session.PanelState);
        CanvasHost.Use(_session.Cursor);
    }

    private void Apply(PanelState state)
    {
        Title = state.Title;
        RootGrid.RequestedTheme = state.DarkChecked ? ElementTheme.Dark : ElementTheme.Light;
        RootGrid.Background = new SolidColorBrush(state.DarkChecked ? BoardColors.Dark : BoardColors.Light);
        TopBar.Apply(state);
        ToolPanel.Apply(state);
        ActionsPanel.Visibility = Panels.Shown.Visibilities[state.ShowsActions];
        ActionsPanel.Apply(state);
        PropertiesPanel.Visibility = Panels.Shown.Visibilities[state.ShowsProperties];
        PropertiesPanel.Apply(state);
    }

    private void FocusCanvas() => Canvas.Focus(FocusState.Programmatic);

    private void RestoreIfMinimised()
    {
        if (AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } presenter)
        {
            presenter.Restore();
        }
    }

    private void ShowAbout()
    {
        _session.TextEdit.Commit();
        _ = _dialogs.ShowAboutAsync();
    }

    private void Window_Closing(Microsoft.UI.Windowing.AppWindowClosingEventArgs closing)
    {
        if (_session.Document.CanCloseWithoutAsking() == false)
        {
            closing.Cancel = true;
            _ = AskThenCloseAsync();
        }
    }

    private async Task AskThenCloseAsync()
    {
        if (await _session.Document.AskBeforeClosingAsync())
        {
            Close();
        }
    }

    private void CloseSession()
    {
        _notifier.WindowClosed();
        _session.Document.AutosaveBeforeExit();
        Dispose();
    }

    private void Canvas_CreateResources(CanvasControl sender, CanvasCreateResourcesEventArgs args) => _objects.ResetCaches();

    private void Canvas_Draw(CanvasControl sender, CanvasDrawEventArgs args) => _scene.Draw(args.DrawingSession, _session.Scene);

    private void Canvas_SizeChanged(object sender, SizeChangedEventArgs args) => _session.Resize((float)args.NewSize.Width, (float)args.NewSize.Height);

    private void Canvas_PointerPressed(object sender, PointerRoutedEventArgs args)
    {
        FocusCanvas();
        Canvas.CapturePointer(args.Pointer);
        _session.PointerPressed(PointerInputs.From(args, Canvas));
    }

    private void Canvas_PointerMoved(object sender, PointerRoutedEventArgs args)
    {
        _session.PointerMoved(PointerInputs.From(args, Canvas));
    }

    private void Canvas_PointerReleased(object sender, PointerRoutedEventArgs args)
    {
        _session.PointerReleased(PointerInputs.From(args, Canvas));
        Canvas.ReleasePointerCapture(args.Pointer);
    }

    private void Canvas_PointerCanceled(object sender, PointerRoutedEventArgs args) => _session.PointerCanceled(PointerInputs.From(args, Canvas));

    private void Canvas_PointerExited(object sender, PointerRoutedEventArgs args) => _session.PointerExited();

    private void Canvas_PointerWheelChanged(object sender, PointerRoutedEventArgs args)
    {
        _session.Wheel(PointerInputs.WheelFrom(args, Canvas));
        args.Handled = true;
    }

    private void Canvas_DoubleTapped(object sender, DoubleTappedRoutedEventArgs args) => _session.DoubleClicked(PointerInputs.At(args.GetPosition(Canvas)));

    private void Canvas_DragOver(object sender, DragEventArgs args) =>
        args.AcceptedOperation = args.DataView.Contains(StandardDataFormats.StorageItems) ? DataPackageOperation.Copy : DataPackageOperation.None;

    private void Canvas_Drop(object sender, DragEventArgs args) => _ = DropAsync(args, args.GetDeferral(), PointerInputs.At(args.GetPosition(Canvas)));

    private async Task DropAsync(DragEventArgs args, DragOperationDeferral deferral, (float X, float Y) position)
    {
        try
        {
            var items = args.DataView.Contains(StandardDataFormats.StorageItems) ? await args.DataView.GetStorageItemsAsync() : Array.Empty<IStorageItem>();
            await _session.Pictures.DropAsync(ExternalFile.AllOf(items), position);
        }
        catch (COMException failure)
        {
            _log.DropNotRead(failure);
            _notifier.Notify("Drop failed: " + failure.Message, NoticeSeverity.Informational);
        }
        finally
        {
            deferral.Complete();
        }
    }

    private void Root_KeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key == VirtualKey.F1)
        {
            args.Handled = true;
            ShowAbout();
            return;
        }

        if (FocusManager.GetFocusedElement(RootGrid.XamlRoot) is Slider)
        {
            return;
        }

        args.Handled |= _session.KeyDownMarksHandled(KeyInputs.From(args.Key));
    }

    private void Root_KeyUp(object sender, KeyRoutedEventArgs args) => args.Handled |= _session.KeyUp(KeyInputs.From(args.Key));
}
