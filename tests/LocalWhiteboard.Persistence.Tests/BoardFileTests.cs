using System.Text;
using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Persistence.Tests.Support;

namespace LocalWhiteboard.Persistence.Tests;

/// <summary>What is written to the board file, and what is read back from it.</summary>
public sealed class BoardFileTests
{
    private static readonly Rgb _red = TestColors.Red;
    private static readonly byte[] _pngBytes = [0x89, 0x50, 0x4E, 0x47, 1, 2, 3, 4];
    private static readonly byte[] _jpegBytes = [0xFF, 0xD8, 0xFF, 9, 9];

    private static BoardDocument Empty => new([], TestBoards.NoAssets);

    [Fact]
    public void Every_kind_of_object_survives_a_round_trip()
    {
        var sample = Sample.Make();

        var back = BoardFiles.Open(BoardFiles.Save(sample.Document));

        Assert.Equal(sample.Objects.Length, back.Objects.Count);
        Assert.Equal(0, back.SkippedObjects);

        var pen = Assert.IsType<StrokeObject>(back.Objects[0]);
        Assert.Equal(StrokeTool.Pen, pen.Tool);
        Assert.True(pen.PressureSensitive);
        Assert.Equal([new PenPoint(1.5f, 2.5f, 0.3f), new PenPoint(10, 20, 0.9f)], pen.Points);
        Assert.Equal(_red, pen.Color);

        var highlighter = Assert.IsType<StrokeObject>(back.Objects[1]);
        Assert.Equal(StrokeTool.Highlighter, highlighter.Tool);
        Assert.Equal(14, highlighter.Width);

        var rectangle = Assert.IsType<ShapeObject>(back.Objects[2]);
        Assert.Equal((ShapeKind.Rectangle, true, 100f), (rectangle.Kind, rectangle.Fill, rectangle.X2));
        Assert.Equal(ShapeKind.Arrow, Assert.IsType<LineObject>(back.Objects[3]).Kind);
        Assert.Equal(-20, Assert.IsType<ShapeObject>(back.Objects[4]).X1);

        var text = Assert.IsType<TextObject>(back.Objects[5]);
        Assert.Equal("Hello\nworld \"quoted\" é", text.Text);
        Assert.Equal(22, text.Size);

        var note = Assert.IsType<NoteObject>(back.Objects[6]);
        Assert.Equal(("sticky", 20f, 180f), (note.Text, note.FontSize, note.Frame.Width));

        Assert.Equal(_pngBytes, back.Assets[Assert.IsType<PictureObject>(back.Objects[7]).AssetId]);
        Assert.Equal(_jpegBytes, back.Assets[Assert.IsType<PictureObject>(back.Objects[8]).AssetId]);
    }

    [Fact]
    public void The_view_background_and_dark_board_survive()
    {
        var document = Empty with { View = new BoardView(12.5f, -40f, 1.75f), Look = new BoardLook("grid", Dark: true) };

        var back = BoardFiles.Open(BoardFiles.Save(document));

        Assert.Equal(document.View, back.View);
        Assert.Equal(("grid", true), (back.Look.Background, back.Look.Dark));
    }

    [Fact]
    public void A_saved_file_says_where_to_get_the_app()
    {
        using var file = System.Text.Json.JsonDocument.Parse(BoardFiles.Save(Empty));

        Assert.Equal(["format", "version", "appUrl"], file.RootElement.EnumerateObject().Take(3).Select(property => property.Name));
        Assert.Equal("https://github.com/jayftee/LocalWhiteboard", file.RootElement.GetProperty("appUrl").GetString());
    }

    [Fact]
    public void Only_pictures_still_on_the_board_are_saved()
    {
        var sample = Sample.Make();

        var back = BoardFiles.Open(BoardFiles.Save(sample.Document));

        Assert.DoesNotContain(sample.UnusedAssetId, back.Assets.Keys);
        Assert.Equal(2, back.Assets.Count);
    }

    [Fact]
    public void A_picture_shown_twice_is_saved_once()
    {
        var board = new Board();
        var id = board.AddAsset(_pngBytes);
        var json = BoardFiles.Save(new BoardDocument([TestBoards.Picture(id), TestBoards.Picture(id)], board.Assets));

        Assert.Single(System.Text.RegularExpressions.Regex.Matches(json, "data:image/png"));
        Assert.Equal(2, BoardFiles.Open(json).Objects.Count);
    }

    [Fact]
    public void Pictures_are_stored_as_data_urls_with_the_type_their_first_bytes_show()
    {
        var board = new Board();
        BoardObject[] pictures =
        [
            TestBoards.Picture(board.AddAsset(_pngBytes)),
            TestBoards.Picture(board.AddAsset(_jpegBytes)),
            TestBoards.Picture(board.AddAsset([0x47, 0x49, 0x46, 0x38, 0x39])),
            TestBoards.Picture(board.AddAsset([0x42, 0x4D, 0, 0])),
            TestBoards.Picture(board.AddAsset([1, 2, 3, 4, 5])),
            TestBoards.Picture(board.AddAsset([0xFF, 0xD8])),
        ];

        var json = BoardFiles.Save(new BoardDocument(pictures, board.Assets));

        Assert.Contains("data:image/jpeg;base64,/9j/CQk=", json, StringComparison.Ordinal);
        Assert.Contains("data:image/gif;base64,", json, StringComparison.Ordinal);
        Assert.Contains("data:image/bmp;base64,", json, StringComparison.Ordinal);
        Assert.Contains("data:image/png;base64,iVBORwECAwQ=", json, StringComparison.Ordinal);
        Assert.Contains("data:image/png;base64,AQIDBAU=", json, StringComparison.Ordinal);
        Assert.Contains("data:image/png;base64,/9g=", json, StringComparison.Ordinal);
    }

    [Fact]
    public void A_picture_whose_bytes_are_missing_is_written_without_them_and_the_file_still_opens()
    {
        var back = BoardFiles.Open(BoardFiles.Save(TestBoards.Picture("gone"), TestBoards.Line()));

        Assert.Equal(2, back.Objects.Count);
        Assert.Empty(back.Assets);
    }

    [Theory]
    [InlineData("values [1, 2, 3]\nand [\n  4,\n  5,\n  6\n] done")]
    [InlineData("tab\there, backslash \\ and \"quotes\"")]
    [InlineData("emoji 😀 and accents éàü and CJK 漢字")]
    [InlineData("line\u2028separator and a \u0001 control character")]
    [InlineData("</script><b>not html</b> & <!-- comment -->")]
    [InlineData("")]
    public void Text_with_awkward_characters_is_not_altered(string words)
    {
        var back = BoardFiles.OpenObjects(BoardFiles.Save(TextOf(words)));

        Assert.Equal(words, Assert.IsType<TextObject>(back[0]).Text);
    }

    [Fact]
    public void Accents_are_written_as_they_are_not_escaped()
    {
        Assert.Contains("\"text\": \"éàü\"", BoardFiles.Save(TextOf("éàü")), StringComparison.Ordinal);
    }

    [Fact]
    public void Numbers_come_back_exactly_even_at_the_extremes()
    {
        float[] values = [float.MaxValue, float.Epsilon, -float.MaxValue, 1e-7f, 123456.789f, 0.1f, -0f, 16_777_217f];
        PenPoint[] points = [.. values.Select(value => new PenPoint(value, -value, 0.5f))];

        var back = BoardFiles.OpenObjects(BoardFiles.Save(StrokeOf(points)));

        Assert.Equal(points, Assert.IsType<StrokeObject>(back[0]).Points);
    }

    [Fact]
    [UseCulture("fr-FR")]
    public void Numbers_are_written_with_a_point_whatever_the_culture()
    {
        var json = BoardFiles.Save(StrokeOf([new PenPoint(1.5f, 2.25f, 0.5f)]));

        Assert.Contains("[1.5, 2.25, 0.5]", json, StringComparison.Ordinal);
        Assert.Equal(1.5f, Assert.IsType<StrokeObject>(BoardFiles.OpenObjects(json)[0]).Points[0].X);
    }

    [Fact]
    public void A_bad_number_in_a_shape_is_written_as_zero_so_the_board_can_still_be_saved_and_opened()
    {
        var shape = new LineObject(ShapeKind.Line, new ShapeCorners(float.NaN, float.PositiveInfinity, 5, 5), new ShapeAppearance(_red, float.NaN, Fill: false));

        var back = BoardFiles.OpenObjects(BoardFiles.Save(shape, TextOf("still here")));

        Assert.Equal(2, back.Count);
        Assert.Equal((0f, 0f, 0f), (Assert.IsAssignableFrom<SpanObject>(back[0]).X1, ((SpanObject)back[0]).Y1, ((SpanObject)back[0]).Width));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void A_bad_number_in_a_pen_point_is_written_as_zero(float bad)
    {
        var damagedStroke = StrokeOf([new PenPoint(1, 2, 0.5f), new PenPoint(bad, 3, bad), new PenPoint(4, 5, 0.5f)]);

        var back = BoardFiles.OpenObjects(BoardFiles.Save(TextOf("a good piece"), damagedStroke));

        Assert.Equal(new PenPoint(0, 3, 0), Assert.IsType<StrokeObject>(back[1]).Points[1]);
    }

    [Fact]
    public void Bad_numbers_in_a_text_note_and_picture_are_written_as_zero()
    {
        BoardObject[] objects =
        [
            new TextObject(new TextBlock("t", float.NaN, float.PositiveInfinity), new TextAppearance(_red, 20), FakeTextMeasurer.Instance),
            new NoteObject("n", new Bounds(float.NaN, 1, float.PositiveInfinity, 50), new NoteAppearance(TestColors.Yellow, float.NaN)),
            new PictureObject("a", new Bounds(1, float.NegativeInfinity, 50, float.NaN)),
        ];

        var json = BoardFiles.Save(objects);

        Assert.DoesNotContain("NaN", json, StringComparison.Ordinal);
        Assert.DoesNotContain("Infinity", json, StringComparison.Ordinal);
        Assert.Equal(3, BoardFiles.OpenObjects(json).Count);
    }

    [Fact]
    public void A_bad_number_in_the_view_is_written_as_zero_and_the_scale_comes_back_in_range()
    {
        var back = BoardFiles.Open(BoardFiles.Save(Empty with { View = new BoardView(float.NaN, float.PositiveInfinity, float.NaN) }));

        Assert.Equal(new BoardView(0, 0, BoardView.MinScale), back.View);
    }

    [Fact]
    public void The_file_is_indented_with_four_spaces_and_one_pen_point_per_line()
    {
        var json = BoardFiles.Save(Sample.Make().Document);
        string[] lines = [.. json.Split('\n').Select(line => line.TrimEnd('\r'))];

        Assert.True(lines.Length > 40);
        Assert.DoesNotContain('\t', json);
        Assert.All(lines.Where(line => line.Length > 0), line => Assert.Equal(0, (line.Length - line.TrimStart(' ').Length) % 4));
        Assert.Contains("    \"format\": \"local-whiteboard\",", lines);
        Assert.Contains("                [1.5, 2.5, 0.3],", lines);
        Assert.DoesNotContain(lines, line => line.Trim() == "1.5,");
        Assert.Contains("\"type\": \"stroke\"", json, StringComparison.Ordinal);
        Assert.Contains("\"kind\": \"rect\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void A_long_stroke_takes_about_one_line_per_point_and_reads_back_whole()
    {
        PenPoint[] points = [.. Enumerable.Range(0, 1000).Select(index => new PenPoint(index * 0.5f, index * 0.25f, 0.5f))];

        var json = BoardFiles.Save(StrokeOf(points));
        var back = BoardFiles.OpenObjects(json);

        Assert.InRange(json.Split('\n').Length, 1000, 1100);
        Assert.Equal(points, Assert.IsType<StrokeObject>(back[0]).Points);
    }

    [Fact]
    public void The_file_still_opens_when_every_line_break_is_removed()
    {
        var json = BoardFiles.Save(TestBoards.Stroke(50), TestBoards.Line());

        var back = BoardFiles.OpenObjects(json.Replace("\r", string.Empty, StringComparison.Ordinal).Replace("\n", string.Empty, StringComparison.Ordinal));

        Assert.Equal(2, back.Count);
    }

    [Fact]
    public void The_streamed_file_and_the_text_form_are_identical()
    {
        var document = Sample.Make().Document with { View = new BoardView(1, 2, 3), Look = new BoardLook("lines", Dark: true) };
        using var stream = new MemoryStream();

        BoardFileWriter.Write(stream, document);

        Assert.Equal(BoardFiles.Save(document), Encoding.UTF8.GetString(stream.ToArray()));
    }

    [Fact]
    public void Writing_leaves_the_stream_open()
    {
        using var stream = new MemoryStream();

        BoardFileWriter.Write(stream, Empty);

        Assert.True(stream.CanWrite);
    }

    [Fact]
    public void A_normal_saved_file_carries_no_session_details()
    {
        var json = BoardFiles.Save(Sample.Make().Document);
        var back = BoardFiles.Open(json);

        Assert.DoesNotContain("sourceFile", json, StringComparison.Ordinal);
        Assert.DoesNotContain("unsaved", json, StringComparison.Ordinal);
        Assert.Null(back.SourceFile);
        Assert.Null(back.Unsaved);
    }

    [Fact]
    public void The_autosave_remembers_the_file_and_whether_it_has_unsaved_changes()
    {
        const string Path = @"C:\Boards\plan.localwhiteboard";
        var autosave = new BoardDocument([TestBoards.Dot()], TestBoards.NoAssets) { SourceFile = Path };

        var dirty = BoardFiles.Open(BoardFiles.Save(autosave with { Unsaved = true }));
        var clean = BoardFiles.Open(BoardFiles.Save(autosave with { Unsaved = false }));

        Assert.Equal((Path, true), (dirty.SourceFile, dirty.Unsaved));
        Assert.Equal((Path, false), (clean.SourceFile, clean.Unsaved));
        Assert.Contains("\"sourceFile\": \"C:\\\\Boards\\\\plan.localwhiteboard\"", BoardFiles.Save(autosave), StringComparison.Ordinal);
    }

    [Fact]
    public void A_file_can_be_opened_from_its_bytes()
    {
        var back = BoardFiles.Reader.Read(Encoding.UTF8.GetBytes(BoardFiles.Save(TextOf("bytes"))));

        Assert.Equal("bytes", Assert.IsType<TextObject>(back.Objects[0]).Text);
    }

    [Fact]
    public void A_file_written_by_the_html_version_still_opens()
    {
        const string Html = """
            {"format":"local-whiteboard","version":1,
             "objs":[
              {"id":"lx3a1","type":"stroke","tool":"pencil","color":"#1b1b1b","width":2.4,"alpha":0.85,"pressure":false,"pts":[[0,0,0.5],[10,10,0.5],[20,5,0.5]]},
              {"id":"lx3a2","type":"shape","kind":"ellipse","x1":10,"y1":10,"x2":110,"y2":60,"color":"#e03131","width":4,"fill":false},
              {"id":"lx3a4","type":"text","x":5,"y":6,"text":"from the web version","size":18,"color":"#fff"},
              {"id":"lx3a6","type":"image","aid":"lx3a7","x":0,"y":0,"w":50,"h":50}
             ],
             "assets":{"lx3a7":"data:image/png;base64,iVBORw0KGgo="},
             "view":{"tx":100,"ty":50,"s":2},"bg":"lines","dark":false}
            """;

        var back = BoardFiles.Open(Html);

        Assert.Equal(4, back.Objects.Count);
        Assert.Equal(0, back.SkippedObjects);
        Assert.Equal(StrokeTool.Pencil, Assert.IsType<StrokeObject>(back.Objects[0]).Tool);
        Assert.Equal(new Rgb(255, 255, 255), Assert.IsType<TextObject>(back.Objects[2]).Color);
        Assert.Equal((new BoardView(100, 50, 2), "lines", 8), (back.View, back.Look.Background, back.Assets["lx3a7"].Length));
    }

    [Fact]
    public void Only_the_local_whiteboard_extension_is_a_board_file()
    {
        Assert.Equal(".localwhiteboard", BoardFile.Extension);
        Assert.True(BoardFile.IsBoardFile(@"C:\x\a.localwhiteboard"));
        Assert.True(BoardFile.IsBoardFile("A.LocalWhiteboard"));
        Assert.False(BoardFile.IsBoardFile("b.whiteboard"));
        Assert.False(BoardFile.IsBoardFile("c.json"));
        Assert.False(BoardFile.IsBoardFile("e.localwhiteboard.txt"));
        Assert.False(BoardFile.IsBoardFile("noextension"));
    }

    [Fact]
    public void An_opened_board_resets_a_board_with_its_objects_and_pictures_and_no_history()
    {
        var sample = Sample.Make();
        var back = BoardFiles.Open(BoardFiles.Save(sample.Document));
        var board = new Board();
        board.Add(TestBoards.Dot());

        board.Reset(back.Objects, back.Assets);

        Assert.Equal(sample.Objects.Length, board.Objects.Count);
        Assert.Equal(2, board.Assets.Count);
        Assert.False(board.CanUndo);
        Assert.False(board.CanRedo);
    }

    [Fact]
    public void Every_tool_and_shape_kind_is_written_with_its_file_name()
    {
        var json = BoardFiles.Save(
            [
                .. Enum.GetValues<StrokeTool>().Select(tool => (BoardObject)new StrokeObject(new StrokeAppearance(tool, _red, 2, false), [new PenPoint(0, 0, 1)])),
                .. Enum.GetValues<ShapeKind>().Select(kind => (BoardObject)SpanObject.Of(kind, new ShapeCorners(0, 0, 5, 5), new ShapeAppearance(_red, 2, false))),
            ]);

        foreach (var name in new[] { "\"pen\"", "\"pencil\"", "\"highlighter\"", "\"rect\"", "\"ellipse\"", "\"triangle\"", "\"diamond\"", "\"line\"", "\"arrow\"", "\"multiline\"", "\"multiarrow\"" })
        {
            Assert.Contains(name, json, StringComparison.Ordinal);
        }

        Assert.Equal(
            [.. Enum.GetValues<StrokeTool>().Cast<object>(), .. Enum.GetValues<ShapeKind>().Cast<object>()],
            BoardFiles.OpenObjects(json).Select(boardObject => boardObject is StrokeObject stroke ? (object)stroke.Tool : ((SpanObject)boardObject).Kind));
    }

    [Fact]
    public void A_stroke_is_written_with_the_see_through_amount_of_its_tool()
    {
        var json = BoardFiles.Save(new StrokeObject(new StrokeAppearance(StrokeTool.Highlighter, _red, 14, false), [new PenPoint(0, 0, 1)]));

        Assert.Contains("\"alpha\": 0.35,", json, StringComparison.Ordinal);
    }

    private static TextObject TextOf(string words) => new(new TextBlock(words, 0, 0), new TextAppearance(_red, 20), FakeTextMeasurer.Instance);

    private static StrokeObject StrokeOf(PenPoint[] points) => new(new StrokeAppearance(StrokeTool.Pen, _red, 4, false), points);

    private sealed record Sample(BoardObject[] Objects, Board Board, string UnusedAssetId)
    {
        public BoardDocument Document => new(Objects, Board.Assets);

        public static Sample Make()
        {
            var board = new Board();
            var pngId = board.AddAsset(_pngBytes);
            var jpegId = board.AddAsset(_jpegBytes);
            var unusedId = board.AddAsset([7, 7, 7]);
            BoardObject[] objects =
            [
                new StrokeObject(new StrokeAppearance(StrokeTool.Pen, _red, 4, PressureSensitive: true), [new PenPoint(1.5f, 2.5f, 0.3f), new PenPoint(10, 20, 0.9f)]),
                new StrokeObject(new StrokeAppearance(StrokeTool.Highlighter, new Rgb(255, 225, 77), 14, PressureSensitive: false), [new PenPoint(0, 0, .5f), new PenPoint(50, 5, .5f)]),
                new ShapeObject(ShapeKind.Rectangle, new ShapeCorners(0, 0, 100, 50), new ShapeAppearance(_red, 3, Fill: true)),
                new LineObject(ShapeKind.Arrow, new ShapeCorners(5, 5, 80, 90), new ShapeAppearance(_red, 2, Fill: false)),
                new ShapeObject(ShapeKind.Diamond, new ShapeCorners(-20, -20, 40, 40), new ShapeAppearance(_red, 2, Fill: false)),
                new TextObject(new TextBlock("Hello\nworld \"quoted\" é", 30, 40), new TextAppearance(_red, 22), FakeTextMeasurer.Instance),
                new NoteObject("sticky", new Bounds(10, 10, 180, 180), new NoteAppearance(TestColors.Yellow, 20)),
                new PictureObject(pngId, new Bounds(0, 0, 200, 100)),
                new PictureObject(jpegId, new Bounds(50, 50, 64, 64)),
            ];
            return new Sample(objects, board, unusedId);
        }
    }
}
