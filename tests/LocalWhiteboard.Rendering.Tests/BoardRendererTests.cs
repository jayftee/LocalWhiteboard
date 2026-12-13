using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Rendering.Drawing;
using LocalWhiteboard.Rendering.Objects;
using LocalWhiteboard.Rendering.Tests.Support;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Graphics.Canvas;
using Windows.UI;

namespace LocalWhiteboard.Rendering.Tests;

[Trait("Category", "Graphics")]
public sealed class BoardRendererTests
{
    private static readonly Color _black = Color.FromArgb(255, 0, 0, 0);
    private static readonly Color _blue = Color.FromArgb(255, 0, 0, 255);

    public static TheoryData<string> Strokes => ["empty", "dot", "smooth pen", "pressure pen", "highlighter", "pencil"];

    public static TheoryData<string, float, float> EveryKindAtEveryZoomAndAngle()
    {
        var cases = new TheoryData<string, float, float>();
        foreach (var kind in Specimens.Kinds)
        {
            foreach (var zoom in (float[])[1f, 0.1f, 0.02f, 0.001f])
            {
                cases.Add(kind, zoom, 0f);
                cases.Add(kind, zoom, 0.7f);
            }
        }

        return cases;
    }

    [GraphicsTheory]
    [MemberData(nameof(EveryKindAtEveryZoomAndAngle))]
    public void EveryKindOfObjectIsDrawnAtAnyZoomAndAngle(string kind, float zoom, float angle)
    {
        var renderer = NewRenderer();
        using var canvas = new Offscreen();

        canvas.Draw(session => renderer.Draw(session, Specimens.Make(kind, angle), zoom), Offscreen.White);
        renderer.DarkBoard = true;
        canvas.Draw(session => renderer.Draw(session, Specimens.Make(kind, angle), zoom, detail: 6f), _black);
    }

    [GraphicsTheory]
    [MemberData(nameof(Strokes))]
    public void EveryKindOfStrokeIsDrawnTwiceFromItsCache(string name)
    {
        var renderer = NewRenderer();
        var stroke = Stroke(name);
        using var canvas = new Offscreen();

        canvas.Draw(session => renderer.Draw(session, stroke), Offscreen.White);
        canvas.Draw(session => renderer.Draw(session, stroke.WithColor(TestColors.Red)), Offscreen.White);
    }

    [GraphicsFact]
    public void AnEmptyTextDrawsNothingAndAnEmptyNoteOnlyItsBox()
    {
        var text = new TextObject(new TextBlock(string.Empty, 50, 50), new TextAppearance(Ink.Default, 40), FakeTextMeasurer.Instance);
        var note = new NoteObject(string.Empty, new Bounds(50, 120, 100, 60), new NoteAppearance(TestColors.Yellow));
        using var canvas = new Offscreen();

        canvas.Draw(session => DrawAll(NewRenderer(), session, [text, note]), Offscreen.White);

        Assert.Equal(Offscreen.White, canvas.PixelAt(60, 70));
        Assert.Equal(Color.FromArgb(255, 0xff, 0xf2, 0xa8), canvas.PixelAt(100, 150));
    }

    [GraphicsFact]
    public void AStrokeIsDrawnWhereItsPointsAre()
    {
        using var canvas = new Offscreen();

        canvas.Draw(session => NewRenderer().Draw(session, Line(Ink.Default, width: 10)), Offscreen.White);

        Assert.Equal(Color.FromArgb(255, 0x1b, 0x1b, 0x1b), canvas.PixelAt(100, 100));
        Assert.Equal(Offscreen.White, canvas.PixelAt(100, 120));
    }

    [GraphicsFact]
    public void AMultiArrowIsDrawnAlongEverySegmentWithItsHeadAlongTheLastThatHasALength()
    {
        var arrow = new MultiLineObject(
            ShapeKind.MultiArrow,
            new ShapeCorners(20, 40, 120, 160),
            new (float X, float Y)[] { (120, 40), (120, 160) },
            new ShapeAppearance(new Rgb(0, 0, 0), 4, Fill: false));
        using var canvas = new Offscreen();

        canvas.Draw(session => NewRenderer().Draw(session, arrow), Offscreen.White);

        Assert.Equal(_black, canvas.PixelAt(70, 40));
        Assert.Equal(_black, canvas.PixelAt(120, 100));
        Assert.Equal(_black, canvas.PixelAt(113, 146));
        Assert.Equal(_black, canvas.PixelAt(127, 146));
        Assert.Equal(Offscreen.White, canvas.PixelAt(70, 100));
    }

    [GraphicsFact]
    public void OnADarkBoardTheDefaultInkIsDrawnNearWhite()
    {
        var renderer = NewRenderer();
        renderer.DarkBoard = true;
        using var canvas = new Offscreen();

        canvas.Draw(session => renderer.Draw(session, Line(Ink.Default, width: 10)), _black);

        Assert.Equal(Color.FromArgb(255, 0xec, 0xec, 0xec), canvas.PixelAt(100, 100));
    }

    [GraphicsFact]
    public void AFilledShapeIsFilledAtTwentyTwoPercentOpacity()
    {
        var rectangle = new ShapeObject(ShapeKind.Rectangle, new ShapeCorners(20, 20, 180, 180), new ShapeAppearance(new Rgb(0, 0, 0), 2, Fill: true));
        using var canvas = new Offscreen();

        canvas.Draw(session => NewRenderer().Draw(session, rectangle), Offscreen.White);

        Assert.InRange(canvas.PixelAt(100, 100).R, 197, 201);
    }

    [GraphicsFact]
    public void ARotatedObjectIsTurnedAboutTheMiddleOfItsFrame()
    {
        var turned = Line(Ink.Default, width: 10).Rotated((100, 100), MathF.PI / 2);
        using var canvas = new Offscreen();

        canvas.Draw(session => NewRenderer().Draw(session, turned), Offscreen.White);

        Assert.NotEqual(Offscreen.White, canvas.PixelAt(100, 60));
        Assert.Equal(Offscreen.White, canvas.PixelAt(60, 100));
    }

    [GraphicsFact]
    public void ANotesShadowFallsDownTheScreenEvenWhenTheNoteIsTurnedOver()
    {
        var note = new NoteObject(string.Empty, new Bounds(50, 50, 100, 100), new NoteAppearance(new Rgb(255, 255, 255)), null, MathF.PI);
        using var canvas = new Offscreen();

        canvas.Draw(session => NewRenderer().Draw(session, note), Offscreen.White);

        Assert.NotEqual(Offscreen.White, canvas.PixelAt(100, 152));
        Assert.Equal(Offscreen.White, canvas.PixelAt(100, 47));
    }

    [GraphicsFact]
    public void ANotesWordsAreClippedToTheNote()
    {
        var note = new NoteObject(string.Concat(Enumerable.Repeat("words ", 60)), new Bounds(50, 50, 100, 60), new NoteAppearance(new Rgb(255, 255, 255)));
        using var canvas = new Offscreen();

        canvas.Draw(session => NewRenderer().Draw(session, note), Offscreen.White);

        Assert.All(Enumerable.Range(0, Offscreen.Size), across => Assert.Equal(Offscreen.White, canvas.PixelAt(across, 125)));
    }

    [GraphicsFact]
    public async Task APictureIsDrawnOnceItIsDecoded()
    {
        var png = await Offscreen.SolidPngAsync(_blue);
        var renderer = new BoardRenderer(_ => png, () => { }, NullLogger.Instance);
        var picture = new PictureObject("asset", new Bounds(50, 50, 100, 100));
        using var canvas = new Offscreen();

        await renderer.PreloadPicturesAsync(canvas.Device, new[] { picture });
        canvas.Draw(session => renderer.Draw(session, picture), Offscreen.White);

        Assert.Equal(_blue, canvas.PixelAt(100, 100));
    }

    [GraphicsFact]
    public async Task APictureIsAPlaceholderWhileItDecodesAndAsksForARedrawWhenItIsReady()
    {
        var png = await Offscreen.SolidPngAsync(_blue);
        var decoded = new TaskCompletionSource();
        var renderer = new BoardRenderer(_ => png, () => decoded.TrySetResult(), NullLogger.Instance);
        var picture = new PictureObject("asset", new Bounds(50, 50, 100, 100));
        using var canvas = new Offscreen();

        canvas.Draw(session => renderer.Draw(session, picture), Offscreen.White);
        var placeholder = canvas.PixelAt(100, 100);
        await decoded.Task.WaitAsync(TimeSpan.FromSeconds(10));
        canvas.Draw(session => renderer.Draw(session, picture), Offscreen.White);

        Assert.NotEqual(Offscreen.White, placeholder);
        Assert.NotEqual(_blue, placeholder);
        Assert.Equal(_blue, canvas.PixelAt(100, 100));
    }

    [GraphicsFact]
    public async Task APictureThatFailsToDecodeStaysAPlaceholderAndIsNotTriedAgain()
    {
        var lookups = 0;
        var redraws = 0;
        var renderer = new BoardRenderer(
            _ =>
            {
                lookups++;
                return [1, 2, 3, 4];
            },
            () => redraws++,
            NullLogger.Instance);
        var picture = new PictureObject("asset", new Bounds(50, 50, 100, 100));
        using var canvas = new Offscreen();

        await renderer.PreloadPicturesAsync(canvas.Device, new[] { picture });
        canvas.Draw(session => renderer.Draw(session, picture), Offscreen.White);
        canvas.Draw(session => renderer.Draw(session, picture), Offscreen.White);

        Assert.Equal((1, 1), (lookups, redraws));
        Assert.NotEqual(Offscreen.White, canvas.PixelAt(100, 100));
    }

    [GraphicsFact]
    public async Task APictureThatFailsToDecodeIsLoggedOnceAsAWarningWithTheReason()
    {
        using var logs = new LogRecorder();
        var renderer = new BoardRenderer(_ => [1, 2, 3, 4], () => { }, logs.CreateLogger<BoardRenderer>());
        var picture = new PictureObject("asset", new Bounds(50, 50, 100, 100));
        using var canvas = new Offscreen();

        await renderer.PreloadPicturesAsync(canvas.Device, new[] { picture });
        canvas.Draw(session => renderer.Draw(session, picture), Offscreen.White);
        canvas.Draw(session => renderer.Draw(session, picture), Offscreen.White);

        var warning = logs.Single(LogLevel.Warning, "A picture could not be decoded");
        Assert.Equal("asset", warning["AssetId"]);
        Assert.NotNull(warning.Exception);
    }

    [GraphicsFact]
    public async Task APictureThatDecodesLogsNothing()
    {
        using var logs = new LogRecorder();
        var png = await Offscreen.SolidPngAsync(_blue);
        var renderer = new BoardRenderer(_ => png, () => { }, logs.CreateLogger<BoardRenderer>());
        using var canvas = new Offscreen();

        await renderer.PreloadPicturesAsync(canvas.Device, new[] { new PictureObject("asset", new Bounds(50, 50, 100, 100)) });

        Assert.Empty(logs.Entries);
    }

    [GraphicsFact]
    public async Task AfterTheDeviceIsLostEveryObjectIsBuiltAgainOnTheNewDevice()
    {
        var png = await Offscreen.SolidPngAsync(_blue);
        var renderer = new BoardRenderer(_ => png, () => { }, NullLogger.Instance);
        BoardObject[] objects = [.. Specimens.Kinds.Select(kind => Specimens.Make(kind)).OrderBy(boardObject => boardObject is PictureObject), Stroke("smooth pen")];
        using (var first = new Offscreen(new CanvasDevice()))
        {
            await renderer.PreloadPicturesAsync(first.Device, objects);
            first.Draw(session => DrawAll(renderer, session, objects), Offscreen.White);
        }

        renderer.ResetCaches();
        using var second = new Offscreen(new CanvasDevice());
        await renderer.PreloadPicturesAsync(second.Device, objects);
        second.Draw(session => DrawAll(renderer, session, objects), Offscreen.White);

        Assert.Equal(_blue, second.PixelAt(60, 50));
    }

    private static BoardRenderer NewRenderer() => new(_ => null, () => { }, NullLogger.Instance);

    private static void DrawAll(BoardRenderer renderer, CanvasDrawingSession session, BoardObject[] objects)
    {
        foreach (var boardObject in objects)
        {
            renderer.Draw(session, boardObject);
        }
    }

    private static StrokeObject Line(Rgb color, float width) =>
        new(new StrokeAppearance(StrokeTool.Pen, color, width, PressureSensitive: false), [new PenPoint(40, 100, 0.5f), new PenPoint(100, 100, 0.5f), new PenPoint(160, 100, 0.5f)]);

    private static StrokeObject Stroke(string name)
    {
        PenPoint[] wavyPoints = [new(10, 20, .2f), new(60, 5, .4f), new(110, 70, .9f), new(90, 120, 1f), new(150, 150, .5f)];
        return name switch
        {
            "empty" => new StrokeObject(new StrokeAppearance(StrokeTool.Pen, Ink.Default, 4, PressureSensitive: false), []),
            "dot" => new StrokeObject(new StrokeAppearance(StrokeTool.Pen, Ink.Default, 4, PressureSensitive: false), [new PenPoint(50, 50, 0.5f)]),
            "pressure pen" => new StrokeObject(new StrokeAppearance(StrokeTool.Pen, Ink.Default, 4, PressureSensitive: true), wavyPoints),
            "highlighter" => new StrokeObject(new StrokeAppearance(StrokeTool.Highlighter, TestColors.Yellow, 14, PressureSensitive: false), wavyPoints),
            "pencil" => new StrokeObject(new StrokeAppearance(StrokeTool.Pencil, Ink.Default, 2.4f, PressureSensitive: false), wavyPoints),
            _ => new StrokeObject(new StrokeAppearance(StrokeTool.Pen, Ink.Default, 4, PressureSensitive: false), wavyPoints),
        };
    }
}
