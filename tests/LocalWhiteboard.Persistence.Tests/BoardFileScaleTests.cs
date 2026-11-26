using System.Diagnostics;
using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Persistence.Tests.Support;
using Xunit.Abstractions;

namespace LocalWhiteboard.Persistence.Tests;

/// <summary>
/// The claims about size: the file is written as a stream rather than built in memory, a board at the limits saves and
/// opens intact, and the limits together still give a file the app is willing to open.
/// </summary>
[Trait("Category", "Slow")]
public sealed class BoardFileScaleTests(ITestOutputHelper output) : IDisposable
{
    private const int PointsPerStroke = 80;
    private const string PictureUrlStart = "data:image/png;base64,";

    private readonly string _folder = Directory.CreateTempSubdirectory("board-file-scale-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void The_file_is_written_to_the_stream_as_it_goes_not_all_at_the_end()
    {
        using var sink = new DiscardingStream();

        BoardFileWriter.Write(sink, Board(StrokesWithTotalPoints(500_000)));

        output.WriteLine($"{sink.TotalBytes:N0} bytes in {sink.WriteCount:N0} writes, the largest {sink.LargestWrite:N0} bytes");
        Assert.True(sink.TotalBytes > 10_000_000, "the test board should be big enough to mean something");
        Assert.True(sink.LargestWrite < 128 * 1024, $"the writer held {sink.LargestWrite:N0} bytes before writing them out");
    }

    [Fact]
    public void Each_picture_is_handed_on_to_the_stream_as_soon_as_it_is_written()
    {
        var board = new Board();
        var pictures = Enumerable.Range(1, 3).Select(index => (BoardObject)TestBoards.Picture(board.AddAsset(PictureOf(index)))).ToArray();
        using var sink = new DiscardingStream();

        BoardFileWriter.Write(sink, new BoardDocument(pictures, board.Assets));

        Assert.True(sink.WriteCount >= 3, $"three pictures arrived in {sink.WriteCount} writes");
        Assert.True(sink.LargestWrite < 2 * Base64Length(PictureOf(1).Length), $"the largest write was {sink.LargestWrite:N0} bytes");
    }

    [Fact]
    public void A_million_points_save_and_open_in_under_two_seconds_each_and_come_back_exactly()
    {
        var objects = StrokesWithTotalPoints(1_000_000);
        var path = Path.Combine(_folder, "million" + BoardFile.Extension);
        BoardFiles.Open(BoardFiles.Save(objects[0]));

        var clock = Stopwatch.StartNew();
        AtomicFile.Write(path, file => BoardFileWriter.Write(file, Board(objects)));

        var saveTime = clock.Elapsed;
        clock.Restart();
        var loaded = BoardFiles.Reader.Read(File.ReadAllBytes(path));
        var openTime = clock.Elapsed;

        output.WriteLine($"1,000,000 points: {new FileInfo(path).Length / 1024.0 / 1024.0:0.0} MB, save {saveTime.TotalSeconds:0.00} s, open {openTime.TotalSeconds:0.00} s");
        Assert.Equal(objects.Length, loaded.Objects.Count);
        Assert.Equal(0, loaded.SkippedObjects);
        Assert.Equal(1_000_000, BoardUsage.Of(loaded.Objects).Points);
        for (var index = 0; index < objects.Length; index += 997)
        {
            Assert.Equal(((StrokeObject)objects[index]).Points, ((StrokeObject)loaded.Objects[index]).Points);
        }

        Assert.InRange(saveTime.TotalSeconds, 0, 2);
        Assert.InRange(openTime.TotalSeconds, 0, 2);
    }

    [Fact]
    public void A_board_at_the_points_limit_saves_to_disk_and_opens_with_every_point()
    {
        var objects = StrokesWithTotalPoints(BoardLimits.MaxPoints);
        var path = Path.Combine(_folder, "full" + BoardFile.Extension);

        AtomicFile.Write(path, file => BoardFileWriter.Write(file, Board(objects)));

        var size = new FileInfo(path).Length;
        var loaded = BoardFiles.Reader.Read(File.ReadAllBytes(path));

        output.WriteLine($"4,000,000 points in {objects.Length:N0} strokes: file is {BoardLimits.Describe(size)}");
        Assert.True(size <= BoardLimits.MaxFileBytes, $"a board at the points limit is {BoardLimits.Describe(size)}, over what the app will open");
        Assert.Equal(BoardLimits.MaxPoints, BoardUsage.Of(loaded.Objects).Points);
        Assert.Equal(objects.Length, loaded.Objects.Count);
    }

    /// <summary>Open refuses a file over 400 MB. A board holding the most points and the most picture bytes is the worst case; Save does not check the size.</summary>
    [Fact]
    public void A_board_at_the_points_limit_and_the_pictures_limit_together_is_still_a_file_the_app_will_open()
    {
        using var pointsOnly = new DiscardingStream();
        BoardFileWriter.Write(pointsOnly, Board(StrokesWithTotalPoints(BoardLimits.MaxPoints)));

        var pictureBytesInFile = Base64Length(BoardLimits.MaxPictureBytes) + PictureUrlStart.Length;
        var worstCase = pointsOnly.TotalBytes + pictureBytesInFile;

        output.WriteLine($"points {BoardLimits.Describe(pointsOnly.TotalBytes)} + pictures {BoardLimits.Describe(pictureBytesInFile)} = {BoardLimits.Describe(worstCase)}");
        Assert.True(worstCase <= BoardLimits.MaxFileBytes, $"a board within every limit can be saved at {BoardLimits.Describe(worstCase)}, more than Open accepts");
    }

    [Fact]
    public void A_board_with_only_pictures_at_their_limit_is_a_file_the_app_will_open()
    {
        var pictureBytesInFile = Base64Length(BoardLimits.MaxPictureBytes) + PictureUrlStart.Length;

        Assert.True(pictureBytesInFile < BoardLimits.MaxFileBytes, $"128 MB of pictures is {BoardLimits.Describe(pictureBytesInFile)} once encoded");
    }

    private static BoardDocument Board(BoardObject[] objects) => new(objects, TestBoards.NoAssets);

    private static long Base64Length(long byteCount) => (byteCount + 2) / 3 * 4;

    private static byte[] PictureOf(int seed) => [.. Enumerable.Range(0, 300_000).Select(index => (byte)(index * seed))];

    /// <summary>A board with the given number of points spread over strokes of at most 80 points, like real ink.</summary>
    private static BoardObject[] StrokesWithTotalPoints(long totalPoints)
    {
        var appearance = new StrokeAppearance(StrokeTool.Pen, TestColors.Red, 4, PressureSensitive: true);
        var strokes = new List<BoardObject>();
        for (long made = 0; made < totalPoints; made += PointsPerStroke)
        {
            var count = (int)Math.Min(PointsPerStroke, totalPoints - made);
            var seed = strokes.Count;
            var points = new PenPoint[count];
            for (var index = 0; index < count; index++)
            {
                points[index] = new PenPoint(((seed % 1000) * 7.31f) + (index * 1.37f), ((seed / 1000) * 11.9f) + (index * 0.73f), (index % 10) / 10f);
            }

            strokes.Add(new StrokeObject(appearance, points));
        }

        return [.. strokes];
    }
}
