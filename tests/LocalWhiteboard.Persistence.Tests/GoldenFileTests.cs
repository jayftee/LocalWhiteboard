using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Persistence.Tests.Support;

namespace LocalWhiteboard.Persistence.Tests;

/// <summary>
/// Reference boards, one per kind of object and one with groups, kept in <c>Golden</c> byte for byte. Each opens to the
/// objects it holds, and saving it again gives the same file.
/// </summary>
public sealed class GoldenFileTests
{
    public static TheoryData<string> Boards => ["strokes", "shapes", "texts", "notes", "pictures", "groups", "multilines", "attached"];

    [Fact]
    public void The_groups_board_opens_with_a_group_nested_in_another()
    {
        var board = Open("groups");
        var ids = board.Objects.Select(boardObject => boardObject.Id).ToArray();

        var inner = board.Grouping.Groups[0];
        var outer = board.Grouping.Groups[1];
        Assert.Equal([ids[0], ids[1]], inner.MemberIds);
        Assert.Equal([inner.Id, ids[2]], outer.MemberIds);
        Assert.Equal(outer.Id, board.Grouping.OutermostOf(ids[0]));
    }

    [Fact]
    public void The_multilines_board_opens_with_the_nodes_of_each_path()
    {
        var paths = Open("multilines").Objects.Cast<MultiLineObject>().ToArray();

        Assert.Equal([ShapeKind.MultiLine, ShapeKind.MultiArrow, ShapeKind.MultiArrow], paths.Select(path => path.Kind));
        Assert.Equal([(0f, 0f), (100f, 0f), (100f, 80.5f), (220f, 140f)], paths[0].Nodes);
        Assert.Equal([(300f, 40f), (360.25f, -20f), (420f, 40f), (360f, 100f), (300f, 40f)], paths[1].Nodes);
        Assert.Equal([(0f, 200f), (150f, 260f)], paths[2].Nodes);
    }

    [Fact]
    public void The_attached_board_opens_with_what_each_end_is_attached_to()
    {
        var objects = Open("attached").Objects;
        var (rectangle, triangle, note) = (objects[0].Id, objects[1].Id, objects[2].Id);

        Assert.Equal(
            [
                new EndAttachments(new Attachment(rectangle, AnchorSide.Right), new Attachment(triangle, AnchorSide.Left)),
                new EndAttachments(null, new Attachment(triangle, AnchorSide.Bottom)),
                new EndAttachments(new Attachment(rectangle, AnchorSide.Bottom), new Attachment(note, AnchorSide.Top)),
                new EndAttachments(new Attachment(note, AnchorSide.Right), null),
            ],
            objects.OfType<LinkObject>().Select(link => link.Attachments));
    }

    [Theory]
    [MemberData(nameof(Boards))]
    public void A_reference_board_opens_whole_and_saves_again_to_the_same_file(string name)
    {
        var referenceText = File.ReadAllText(PathOf(name));

        var opened = BoardFiles.Reader.Read(File.ReadAllBytes(PathOf(name)));
        var saved = BoardFiles.Save(opened);

        Assert.Equal(0, opened.SkippedObjects);
        Assert.Equal(referenceText, saved);
    }

    [Fact]
    public void The_strokes_board_opens_with_its_tools_points_angles_and_settings()
    {
        var board = Open("strokes");
        var strokes = board.Objects.Cast<StrokeObject>().ToArray();

        Assert.Equal([StrokeTool.Pen, StrokeTool.Pencil, StrokeTool.Highlighter, StrokeTool.Pen, StrokeTool.Pen], strokes.Select(stroke => stroke.Tool));
        Assert.Equal([new PenPoint(10, 20, 0.3f), new PenPoint(15.5f, 22.25f, 0.45f), new PenPoint(30, 40, 0.9f), new PenPoint(52.125f, 41, 0.7f)], strokes[0].Points);
        Assert.Equal((Rgb.Parse("#e03131"), 2.4f, false), (strokes[1].Color, strokes[1].Width, strokes[1].PressureSensitive));
        Assert.Equal(30.0, strokes[2].Angle * 180.0 / Math.PI, 3);
        Assert.Single(strokes[3].Points);
        Assert.Equal(-12.3456, strokes[4].Angle * 180.0 / Math.PI, 3);
        Assert.Equal(new BoardLook("grid", Dark: true, Snap: true), board.Look);
        Assert.Equal(new BoardView(158.4f, 100.100006f, 1f), board.View);
    }

    [Fact]
    public void The_shapes_board_opens_with_every_closed_shape_and_straight_line()
    {
        var shapes = Open("shapes").Objects.Cast<SpanObject>().ToArray();

        Assert.Equal(
            [ShapeKind.Rectangle, ShapeKind.Ellipse, ShapeKind.Triangle, ShapeKind.Diamond, ShapeKind.Line, ShapeKind.Arrow],
            shapes.Select(shape => shape.Kind));
        Assert.Equal([true, false, true, false, false, false], shapes.Select(shape => shape.Fill));
        Assert.Equal(new ShapeCorners(200, 150, 80, 220), shapes[5].Corners);
        Assert.Equal(2.5f, shapes[5].Width);
        Assert.Equal(MathF.PI / 2, shapes[2].Angle, 1e-5f);
    }

    [Fact]
    public void The_texts_board_opens_with_its_wrap_widths_and_styles()
    {
        var texts = Open("texts").Objects.Cast<TextObject>().ToArray();

        Assert.Equal([0f, 160f, 0f, 220f, 0f], texts.Select(text => text.WrapWidth));
        Assert.Equal(new TextStyle(Bold: true, Italic: true, Underline: true, Align: TextAlign.Center), texts[2].Style);
        Assert.Equal("Every style\non two lines", texts[2].Text);
        Assert.Equal("Right aligned, accents éàü, \"quotes\", tab\there, emoji 😀", texts[3].Text);
        Assert.Equal(new TextStyle(Align: TextAlign.Right), texts[3].Style);
        Assert.Equal(new TextStyle(Bold: true), texts[4].Style);
        Assert.Equal(new Rgb(0, 0, 0), texts[4].Color);
    }

    [Fact]
    public void The_notes_board_opens_with_its_frames_sizes_and_styles()
    {
        var notes = Open("notes").Objects.Cast<NoteObject>().ToArray();

        Assert.Equal(new Bounds(220, 0, 240, 120), notes[1].Frame);
        Assert.Equal([18f, 24f, 12f], notes.Select(note => note.FontSize));
        Assert.Equal(new TextStyle(Bold: true, Underline: true, Align: TextAlign.Right), notes[1].Style);
        Assert.Equal(new TextStyle(Italic: true, Align: TextAlign.Center), notes[2].Style);
        Assert.Equal(string.Empty, notes[2].Text);
        Assert.Equal("none", Open("notes").Look.Background);
    }

    [Fact]
    public void The_pictures_board_opens_with_the_pictures_it_shows_and_not_the_one_it_dropped()
    {
        var board = Open("pictures");
        var pictures = board.Objects.Cast<PictureObject>().ToArray();

        Assert.Equal(["pngpicture", "jpegpicture", "gifpicture", "bmppicture"], pictures.Select(picture => picture.AssetId));
        Assert.Equal(["pngpicture", "jpegpicture", "gifpicture", "bmppicture"], board.Assets.Keys);
        Assert.Equal([0x89, 0x50, 0x4E, 0x47], board.Assets["pngpicture"].Take(4));
        Assert.Equal([0xFF, 0xD8], board.Assets["jpegpicture"].Take(2));
        Assert.Equal(new Bounds(200, 0, 80, 80), pictures[1].Frame);
    }

    private static string PathOf(string name) => Path.Combine(AppContext.BaseDirectory, "Golden", name + BoardFile.Extension);

    private static BoardDocument Open(string name) => BoardFiles.Reader.Read(File.ReadAllBytes(PathOf(name)));
}
