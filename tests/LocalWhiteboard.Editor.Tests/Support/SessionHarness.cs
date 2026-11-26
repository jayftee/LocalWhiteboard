using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Support;

/// <summary>A session on an 800 × 600 canvas with fake ports, counting the events it raises.</summary>
internal sealed class SessionHarness : IDisposable
{
    public SessionHarness()
    {
        Session = new EditorSession(new EditorPorts
        {
            Clock = Clock,
            Notifier = Notifier,
            TextMeasurer = FakeTextMeasurer.Instance,
            Clipboard = Clipboard,
            ImageDecoder = ImageDecoder,
            PictureRenderer = PictureRenderer,
            FileDialogs = FileDialogs,
            Dialogs = Dialogs,
            Worker = Worker,
            Folders = Folders.DataFolders,
            Logs = Logs,
        });
        Session.Resize(800, 600);
        Session.RedrawNeeded += (_, _) => Redraws++;
        Session.PanelStateChanged += (_, _) => PanelChanges++;
        Session.CursorChanged += (_, _) => CursorChanges++;
    }

    public HarnessClock Clock { get; } = new();

    public FakeNotifier Notifier { get; } = new();

    public FakeClipboard Clipboard { get; } = new();

    public FakeImageDecoder ImageDecoder { get; } = new();

    public FakePictureRenderer PictureRenderer { get; } = new();

    public FakeFileDialogs FileDialogs { get; } = new();

    public FakeDialogs Dialogs { get; } = new();

    public FakeWorker Worker { get; } = new();

    public TestFolders Folders { get; } = new();

    public LogRecorder Logs { get; } = new();

    public EditorSession Session { get; }

    public int Redraws { get; private set; }

    public int PanelChanges { get; private set; }

    public int CursorChanges { get; private set; }

    public void ForgetEvents() => Redraws = PanelChanges = CursorChanges = 0;

    /// <summary>A left mouse press and release at one screen point.</summary>
    public void Click(float across, float down, Modifiers modifiers = Modifiers.None)
    {
        Session.PointerPressed(Press.Mouse(across, down) with { Modifiers = modifiers });
        Session.PointerReleased(Press.Mouse(across, down) with { Modifiers = modifiers });
    }

    /// <summary>A left mouse press, one move and a release, between two screen points.</summary>
    public void Drag((float X, float Y) from, (float X, float Y) to, Modifiers modifiers = Modifiers.None)
    {
        Session.PointerPressed(Press.Mouse(from.X, from.Y) with { Modifiers = modifiers });
        Session.PointerMoved(Press.Mouse(to.X, to.Y) with { Modifiers = modifiers });
        Session.PointerReleased(Press.Mouse(to.X, to.Y) with { Modifiers = modifiers });
    }

    /// <summary>Switches to Select, puts the objects on a fresh board and selects them all.</summary>
    public BoardObject[] SelectOnNewBoard(params BoardObject[] boardObjects)
    {
        Session.SetTool(SelectTool.Instance);
        Session.Board.Reset(boardObjects, TestBoards.NoAssets);
        foreach (var boardObject in boardObjects)
        {
            Session.Selection.Add(boardObject.Id);
        }

        return boardObjects;
    }

    /// <summary>Puts a text or note alone on a fresh board, selects it and presses F2 to edit it.</summary>
    public BoardObject EditOnNewBoard(BoardObject boardObject)
    {
        SelectOnNewBoard(boardObject);
        Session.KeyDown(new KeyInput(Key.F2));
        return boardObject;
    }

    public void Dispose()
    {
        Session.Dispose();
        Folders.Dispose();
    }
}
