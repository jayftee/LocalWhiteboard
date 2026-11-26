using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;

namespace LocalWhiteboard.Domain.Tests.Support;

/// <summary>Builders for boards of a known size.</summary>
internal static class TestBoards
{
    public static readonly IReadOnlyDictionary<string, byte[]> NoAssets = new Dictionary<string, byte[]>();

    private static readonly StrokeAppearance _ink = new(StrokeTool.Pen, TestColors.Red, 4, PressureSensitive: false);

    public static StrokeObject Dot(float across = 0, float down = 0) => new(_ink, [new PenPoint(across, down, 0.5f)]);

    /// <summary>A stroke of exactly <paramref name="pointCount"/> points; the numbers are arbitrary but full-precision, like real ink.</summary>
    public static StrokeObject Stroke(int pointCount)
    {
#pragma warning disable CA5394 // Test data only: the numbers need to be repeatable, not secure.
        var random = new Random(1);
        var points = new PenPoint[pointCount];
        for (var index = 0; index < points.Length; index++)
        {
            points[index] = new PenPoint((float)((random.NextDouble() * 10_000) - 5_000), (float)((random.NextDouble() * 10_000) - 5_000), (float)random.NextDouble());
        }
#pragma warning restore CA5394

        return new StrokeObject(_ink with { PressureSensitive = true }, points);
    }

    public static BoardObject[] Dots(int count) => [.. Enumerable.Range(0, count).Select(index => (BoardObject)Dot(index % 1000, index / 1000))];

    /// <summary>A stroke made only of its point count, so a board at the 4-million-point limit does not need 4 million random numbers.</summary>
    public static StrokeObject BlankStroke(int pointCount) => new(_ink, new PenPoint[pointCount]);

    public static PictureObject Picture(string assetId) => new(assetId, new Bounds(0, 0, 10, 10));

    public static ShapeObject Line() => new(ShapeKind.Line, new ShapeCorners(0, 0, 5, 5), new ShapeAppearance(TestColors.Red, 2, Fill: false));

    public static Board WithObjects(IReadOnlyList<BoardObject> objects)
    {
        var board = new Board();
        board.Reset(objects, NoAssets);
        return board;
    }

    public static int ToInt(this long value) => checked((int)value);
}
