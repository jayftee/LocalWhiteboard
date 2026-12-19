using System.Numerics;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Rendering.Drawing;
using Microsoft.Extensions.Logging;
using Microsoft.Graphics.Canvas;

namespace LocalWhiteboard.Rendering.Objects;

/// <summary>
/// Draws board objects with Win2D. Paths, polygons, text layouts and bitmaps are built once and cached;
/// they belong to the device they were built on, so <see cref="ResetCaches"/> must be called when the device is lost.
/// </summary>
public sealed class BoardRenderer
{
    private readonly StrokePainter _strokePainter = new();
    private readonly ShapePainter _shapePainter = new();
    private readonly TextPainter _textPainter = new();
    private readonly PicturePainter _picturePainter;
    private readonly Dictionary<Type, Action<CanvasDrawingSession, BoardObject, DrawSettings>> _painters;

    /// <summary>Initializes a new instance of the <see cref="BoardRenderer"/> class.</summary>
    /// <param name="assetLookup">Returns the encoded bytes of a picture asset, or null when there are none.</param>
    /// <param name="invalidate">Asks for a redraw; called when a picture has finished decoding, or failed to.</param>
    /// <param name="log">Where a picture that fails to decode is logged, as a warning (ADR 0010).</param>
    public BoardRenderer(Func<string, byte[]?> assetLookup, Action invalidate, ILogger log)
    {
        ArgumentNullException.ThrowIfNull(assetLookup);
        ArgumentNullException.ThrowIfNull(invalidate);
        ArgumentNullException.ThrowIfNull(log);
        _picturePainter = new PicturePainter(assetLookup, invalidate, log);
        _painters = new()
        {
            [typeof(StrokeObject)] = (session, boardObject, settings) => _strokePainter.Draw(session, (StrokeObject)boardObject, settings),
            [typeof(ShapeObject)] = (session, boardObject, settings) => _shapePainter.Draw(session, (ShapeObject)boardObject, settings),
            [typeof(LineObject)] = (session, boardObject, settings) => LinePainter.Draw(session, (LineObject)boardObject, settings),
            [typeof(MultiLineObject)] = (session, boardObject, settings) => LinePainter.Draw(session, (MultiLineObject)boardObject, settings),
            [typeof(TextObject)] = (session, boardObject, settings) => _textPainter.DrawText(session, (TextObject)boardObject, settings),
            [typeof(NoteObject)] = (session, boardObject, _) => _textPainter.DrawNote(session, (NoteObject)boardObject),
            [typeof(PictureObject)] = (session, boardObject, _) => _picturePainter.Draw(session, (PictureObject)boardObject),
        };
    }

    /// <summary>Gets or sets a value indicating whether the board is dark, so the default ink is drawn near-white. The stored colour never changes.</summary>
    public bool DarkBoard { get; set; }

    /// <summary>Forgets every cached path, polygon, text layout and picture. Call it when the graphics device is recreated.</summary>
    public void ResetCaches()
    {
        _strokePainter.Reset();
        _shapePainter.Reset();
        _textPainter.Reset();
        _picturePainter.Reset();
    }

    /// <summary>Draws one object. A rotated object is drawn in its own frame, with the drawing rotated about the frame's middle.</summary>
    /// <param name="session">The session to draw with, already transformed from the board to the target.</param>
    /// <param name="boardObject">The object.</param>
    /// <param name="zoom">How many screen pixels one board unit covers; it decides how much detail is worth drawing.</param>
    /// <param name="detail">1 for full detail; larger draws bigger strokes coarsely too, to keep a crowded view fast.</param>
    public void Draw(CanvasDrawingSession session, BoardObject boardObject, float zoom = 1f, float detail = 1f)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(boardObject);
        if (DetailLevel.IsTooSmallToSee(boardObject.Bounds, zoom))
        {
            return;
        }

        var settings = new DrawSettings(zoom, detail, DarkBoard);
        if (boardObject.Angle == 0f)
        {
            DrawUpright(session, boardObject, settings);
            return;
        }

        DrawRotated(session, boardObject, settings);
    }

    /// <summary>Decodes every picture among the objects, so a following draw (such as a PNG export) finds them ready.</summary>
    /// <param name="device">The device to decode on.</param>
    /// <param name="objects">The objects about to be drawn.</param>
    /// <returns>A task that completes when every picture is decoded or has failed to.</returns>
    public Task PreloadPicturesAsync(CanvasDevice device, IEnumerable<BoardObject> objects)
    {
        ArgumentNullException.ThrowIfNull(device);
        ArgumentNullException.ThrowIfNull(objects);
        return _picturePainter.PreloadAsync(device, objects);
    }

    private void DrawRotated(CanvasDrawingSession session, BoardObject boardObject, DrawSettings settings)
    {
        var saved = session.Transform;
        var (middleX, middleY) = boardObject.Middle;
        session.Transform = Matrix3x2.CreateRotation(boardObject.Angle, new Vector2(middleX, middleY)) * saved;
        try
        {
            DrawUpright(session, boardObject, settings);
        }
        finally
        {
            session.Transform = saved;
        }
    }

    private void DrawUpright(CanvasDrawingSession session, BoardObject boardObject, DrawSettings settings)
    {
        if (_painters.TryGetValue(boardObject.GetType(), out var paint))
        {
            paint(session, boardObject, settings);
        }
    }
}
