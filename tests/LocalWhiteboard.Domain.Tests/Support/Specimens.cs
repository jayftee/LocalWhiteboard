using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;

namespace LocalWhiteboard.Domain.Tests.Support;

/// <summary>One of every kind of object, so a property that must hold for all of them can be tested once.</summary>
internal static class Specimens
{
    public const string ShortWords = "some text here";

    public const string LongWords = "some text here and then a good deal more words";

    private static readonly ShapeAppearance _filled = new(TestColors.Red, 4, Fill: true);
    private static readonly ShapeAppearance _outlined = new(TestColors.Red, 4, Fill: false);

    private static readonly Dictionary<string, Func<float, BoardObject>> _makers = new()
    {
        ["stroke"] = angle => new StrokeObject(
            new StrokeAppearance(StrokeTool.Pen, TestColors.Red, 6, PressureSensitive: true),
            [new PenPoint(10, 20, .5f), new PenPoint(60, 5, .6f), new PenPoint(110, 70, .7f), new PenPoint(90, 120, .8f)],
            null,
            angle),
        ["flat stroke"] = angle => new StrokeObject(
            new StrokeAppearance(StrokeTool.Pen, TestColors.Red, 6, PressureSensitive: false),
            [new PenPoint(0, 0, .5f), new PenPoint(100, 0, .5f)],
            null,
            angle),
        ["rectangle"] = angle => Shape(ShapeKind.Rectangle, new ShapeCorners(10, 20, 110, 80), _filled, angle),
        ["ellipse"] = angle => Shape(ShapeKind.Ellipse, new ShapeCorners(10, 20, 110, 80), _filled, angle),
        ["triangle"] = angle => Shape(ShapeKind.Triangle, new ShapeCorners(10, 20, 110, 80), _filled, angle),
        ["diamond"] = angle => Shape(ShapeKind.Diamond, new ShapeCorners(10, 20, 110, 80), _filled, angle),
        ["line"] = angle => Shape(ShapeKind.Line, new ShapeCorners(10, 20, 90, 80), _outlined, angle),
        ["arrow"] = angle => Shape(ShapeKind.Arrow, new ShapeCorners(90, 20, 10, 80), _outlined, angle),
        ["multi-line"] = angle => (BoardObject)Path(ShapeKind.MultiLine).Rotated((60, 50), angle),
        ["multi-arrow"] = angle => (BoardObject)Path(ShapeKind.MultiArrow).Rotated((60, 50), angle),
        ["note"] = angle => new NoteObject("note", new Bounds(10, 20, 100, 60), new NoteAppearance(TestColors.Yellow), null, angle),
        ["picture"] = angle => new PictureObject("asset", new Bounds(10, 20, 100, 60), null, angle),
        ["text"] = angle => Text(new TextBlock(ShortWords, 10, 20), default, angle),
        ["wrapped text"] = angle => Text(new TextBlock(LongWords, 10, 20, 130f), default, angle),
        ["styled text"] = angle => Text(new TextBlock(ShortWords, 10, 20), new TextStyle(Bold: true, Italic: true, Underline: true, Align: TextAlign.Center), angle),
        ["styled wrapped text"] = angle => Text(new TextBlock(LongWords, 10, 20, 130f), new TextStyle(Bold: true, Align: TextAlign.Right), angle),
        ["styled note"] = angle => new NoteObject(
            "note",
            new Bounds(10, 20, 100, 60),
            new NoteAppearance(TestColors.Yellow, 18f, new TextStyle(Italic: true, Underline: true, Align: TextAlign.Center)),
            null,
            angle),
    };

    /// <summary>Gets every kind of object. All of them can be rotated.</summary>
    public static IReadOnlyList<string> Kinds => [.. _makers.Keys];

    /// <summary>Gets the kinds whose frame can be made any width and height (text takes a font size, or a wrap width, instead).</summary>
    public static IReadOnlyList<string> FreelySizedKinds => [.. Kinds.Where(kind => kind.Contains("text", StringComparison.Ordinal) == false)];

    public static TheoryData<string> Names => [.. Kinds];

    /// <summary>Gets the kinds that keep an angle when rotated: all but the multi-lines, whose nodes are rotated instead.</summary>
    public static IReadOnlyList<string> AngledKinds => [.. Kinds.Where(kind => kind.StartsWith("multi-", StringComparison.Ordinal) == false)];

    public static BoardObject Make(string name, float angle = 0f) => _makers[name](angle);

    /// <summary>Points that are part of the object, where they now appear on the board.</summary>
    public static (float X, float Y)[] OnObject(BoardObject specimen) => specimen switch
    {
        StrokeObject stroke => [.. stroke.WorldPoints().Select(point => (point.X, point.Y))],
        LineObject line => EndsAndMiddle(line),
        MultiLineObject path => [.. path.Nodes],
        _ => [.. GeometryMath.FrameCorners(specimen.Frame, specimen.Angle), specimen.Middle],
    };

    /// <summary>Points that are certainly on the object (inside a filled shape, on a line or a stroke), where they now appear on the board.</summary>
    public static (float X, float Y)[] SurelyOn(BoardObject specimen) => specimen switch
    {
        StrokeObject or LineObject or MultiLineObject => OnObject(specimen),
        ShapeObject { Kind: ShapeKind.Rectangle } or NoteObject or PictureObject or TextObject =>
        [
            FrameCorner(specimen, (0.5f, 0.5f)), FrameCorner(specimen, (0.9f, 0.5f)), FrameCorner(specimen, (0.1f, 0.5f)),
            FrameCorner(specimen, (0.5f, 0.9f)), FrameCorner(specimen, (0.5f, 0.1f)),
        ],
        _ => [FrameCorner(specimen, (0.5f, 0.5f)), FrameCorner(specimen, (0.5f, 0.75f)), FrameCorner(specimen, (0.5f, 0.3f))],
    };

    /// <summary>The point of the frame at the given fractions of its width and height, where it now appears on the board.</summary>
    public static (float X, float Y) FrameCorner(BoardObject specimen, (float X, float Y) fraction)
    {
        var frame = specimen.Frame;
        return GeometryMath.Rotate((frame.X + (frame.Width * fraction.X), frame.Y + (frame.Height * fraction.Y)), specimen.Middle, specimen.Angle);
    }

    private static MultiLineObject Path(ShapeKind kind) => new(kind, new ShapeCorners(10, 20, 110, 80), [(60, 20), (60, 80)], _outlined);

    private static TextObject Text(TextBlock block, TextStyle style, float angle) =>
        new(block, new TextAppearance(TestColors.Red, 20, style), FakeTextMeasurer.Instance, null, angle);

    private static SpanObject Shape(ShapeKind kind, ShapeCorners corners, ShapeAppearance appearance, float angle) => SpanObject.Of(kind, corners, appearance, null, angle);

    private static (float X, float Y)[] EndsAndMiddle(LineObject line)
    {
        var (start, end) = line.Ends();
        return [start, end, ((start.X + end.X) / 2, (start.Y + end.Y) / 2)];
    }
}
