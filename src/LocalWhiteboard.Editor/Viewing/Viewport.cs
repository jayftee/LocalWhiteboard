using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Viewing;

/// <summary>
/// The view of the board: where it is panned to and how far it is zoomed, over a canvas of a given size. The middle of the
/// canvas never leaves the workspace.
/// </summary>
public sealed class Viewport
{
    /// <summary>The smallest zoom: far enough out to see the whole workspace.</summary>
    public const float MinScale = 0.005f;

    /// <summary>The largest zoom.</summary>
    public const float MaxScale = 20f;

    private const float Edge = BoardLimits.WorkspaceExtent;
    private const float ZoomStep = 1.25f;
    private const float WheelZoomRate = 0.0015f;
    private const float FitMargin = 80f;
    private const float MaxFitScale = 4f;

    private readonly TimeProvider _clock;
    private long? _lastChange;

    /// <summary>Initializes a new instance of the <see cref="Viewport"/> class, at 100% with no pan.</summary>
    /// <param name="clock">The time source that says whether the view is still moving.</param>
    public Viewport(TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        _clock = clock;
    }

    /// <summary>Raised after every change to the pan or zoom.</summary>
    public event EventHandler? Changed;

    /// <summary>Gets a value indicating whether the view changed less than <see cref="LevelOfDetail.MovingFor"/> ago.</summary>
    public bool IsMoving => _lastChange is { } last && _clock.GetElapsedTime(last) < LevelOfDetail.MovingFor;

    /// <summary>Gets the current pan and zoom.</summary>
    public BoardView View => new(PanX, PanY, Scale);

    /// <summary>Gets the zoom as the whole percentage the toolbar shows.</summary>
    public int ZoomPercent => (int)MathF.Round(Scale * 100);

    /// <summary>Gets the middle of the canvas, in screen units.</summary>
    public (float X, float Y) Middle => (CanvasWidth / 2, CanvasHeight / 2);

    /// <summary>Gets the point on the board at the middle of the canvas.</summary>
    public (float X, float Y) MiddleOnBoard => ToBoard(Middle);

    /// <summary>Gets the part of the board the canvas shows, including any of it beyond the workspace.</summary>
    public Bounds VisibleArea => new(-PanX / Scale, -PanY / Scale, CanvasWidth / Scale, CanvasHeight / Scale);

    private float PanX { get; set; }

    private float PanY { get; set; }

    private float Scale { get; set; } = 1f;

    private float CanvasWidth { get; set; }

    private float CanvasHeight { get; set; }

    /// <summary>Takes the canvas's new size. The view itself does not move.</summary>
    /// <param name="width">The canvas width, in screen units.</param>
    /// <param name="height">The canvas height, in screen units.</param>
    public void Resize(float width, float height)
    {
        CanvasWidth = width;
        CanvasHeight = height;
    }

    /// <summary>The board point under a screen point, pulled back onto the workspace edge when it is past it.</summary>
    /// <param name="screen">The screen point.</param>
    /// <returns>The board point.</returns>
    public (float X, float Y) ToBoard((float X, float Y) screen) =>
        (Math.Clamp((screen.X - PanX) / Scale, -Edge, Edge), Math.Clamp((screen.Y - PanY) / Scale, -Edge, Edge));

    /// <summary>Where a board point shows on the screen.</summary>
    /// <param name="board">The board point.</param>
    /// <returns>The screen point.</returns>
    public (float X, float Y) ToScreen((float X, float Y) board) => ((board.X * Scale) + PanX, (board.Y * Scale) + PanY);

    /// <summary>Shows a saved view, kept on the workspace.</summary>
    /// <param name="view">The view to show.</param>
    public void Show(BoardView view) => Set(view);

    /// <summary>Pans to a new position at the same zoom, kept on the workspace.</summary>
    /// <param name="panX">The new horizontal pan, in screen units.</param>
    /// <param name="panY">The new vertical pan, in screen units.</param>
    public void PanTo(float panX, float panY) => Set(panX, panY, Scale);

    /// <summary>Zooms by a factor, keeping the board point under a screen point where it is. The zoom stops at its limits.</summary>
    /// <param name="screen">The screen point to zoom about.</param>
    /// <param name="factor">How much bigger the board should look.</param>
    public void ZoomAt((float X, float Y) screen, float factor)
    {
        var scale = Math.Clamp(Scale * factor, MinScale, MaxScale);
        var applied = scale / Scale;
        Set(screen.X - ((screen.X - PanX) * applied), screen.Y - ((screen.Y - PanY) * applied), scale);
    }

    /// <summary>Zooms in by a quarter about the middle of the canvas.</summary>
    public void ZoomIn() => ZoomAt(Middle, ZoomStep);

    /// <summary>Zooms out by a quarter about the middle of the canvas.</summary>
    public void ZoomOut() => ZoomAt(Middle, 1 / ZoomStep);

    /// <summary>Goes back to 100%, keeping what is in the middle of the canvas where it is.</summary>
    public void ResetZoom() => ZoomAt(Middle, 1f / Scale);

    /// <summary>
    /// Shows all the content, centred, as large as fits with a margin all round but no larger than 400%. With no content the
    /// view goes back to no pan at 100%.
    /// </summary>
    /// <param name="content">The box around all the content, or null when the board is empty.</param>
    public void Fit(Bounds? content)
    {
        if (content is not { } box)
        {
            Set(0, 0, 1);
            return;
        }

        var scale = Math.Clamp(
            MathF.Min((CanvasWidth - (2 * FitMargin)) / MathF.Max(box.Width, 1), (CanvasHeight - (2 * FitMargin)) / MathF.Max(box.Height, 1)),
            MinScale,
            MaxFitScale);
        var (middleX, middleY) = box.Middle;
        Set((CanvasWidth / 2) - (middleX * scale), (CanvasHeight / 2) - (middleY * scale), scale);
    }

    /// <summary>
    /// Acts on a turn of the mouse wheel: the horizontal wheel scrolls sideways, Shift scrolls sideways the other way, Alt
    /// scrolls up and down, and otherwise the wheel zooms about the pointer.
    /// </summary>
    /// <param name="wheel">The wheel turn.</param>
    public void Wheel(WheelInput wheel)
    {
        if (wheel.IsHorizontal)
        {
            PanTo(PanX - wheel.Delta, PanY);
        }
        else if (wheel.Modifiers.HasFlag(Modifiers.Shift))
        {
            PanTo(PanX + wheel.Delta, PanY);
        }
        else if (wheel.Modifiers.HasFlag(Modifiers.Alt))
        {
            PanTo(PanX, PanY + wheel.Delta);
        }
        else
        {
            ZoomAt(wheel.Position, MathF.Exp(wheel.Delta * WheelZoomRate));
        }
    }

    /// <summary>Starts a two-finger pinch from where the fingers touched down.</summary>
    /// <param name="first">Where the first finger touched down, in screen units.</param>
    /// <param name="second">Where the second finger touched down, in screen units.</param>
    /// <returns>The pinch, which moves this view as the fingers move.</returns>
    public Pinch StartPinch((float X, float Y) first, (float X, float Y) second) => new(this, first, second);

    /// <summary>Changes the pan and zoom, then keeps the middle of the canvas on the workspace.</summary>
    /// <param name="view">The new pan and zoom.</param>
    internal void Set(BoardView view)
    {
        PanX = view.PanX;
        PanY = view.PanY;
        Scale = view.Scale;
        KeepMiddleOnWorkspace();
        _lastChange = _clock.GetTimestamp();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Set(float panX, float panY, float scale) => Set(new BoardView(panX, panY, scale));

    private void KeepMiddleOnWorkspace()
    {
        var (halfWidth, halfHeight) = Middle;
        var middleX = (halfWidth - PanX) / Scale;
        var middleY = (halfHeight - PanY) / Scale;
        var clampedX = Math.Clamp(middleX, -Edge, Edge);
        var clampedY = Math.Clamp(middleY, -Edge, Edge);
        if (clampedX != middleX)
        {
            PanX = halfWidth - (clampedX * Scale);
        }

        if (clampedY != middleY)
        {
            PanY = halfHeight - (clampedY * Scale);
        }
    }
}
