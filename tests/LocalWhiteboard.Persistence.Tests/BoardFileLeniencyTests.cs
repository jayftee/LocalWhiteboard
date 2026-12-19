using System.Text;
using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Persistence.Tests.Support;

namespace LocalWhiteboard.Persistence.Tests;

/// <summary>Damaged, foreign, hand-written and unusual files: what the reader skips, defaults and refuses.</summary>
public sealed class BoardFileLeniencyTests
{
    [Fact]
    public void Damaged_objects_are_skipped_and_counted_and_the_good_ones_kept()
    {
        const string Json = """
            {"format":"local-whiteboard","objs":[
              {"type":"shape","kind":"rect"},
              {"type":"mystery"},
              {"type":"stroke","tool":"pen","color":"#000","width":2,"pts":[]},
              {"type":"stroke","tool":"pen","color":"#000","width":2},
              {"type":"stroke","tool":"pen","color":"#000","width":2,"pts":[[1]]},
              {"type":"stroke","tool":"pen","color":"#000","width":2,"pts":[[1,"two"]]},
              {"type":"stroke","tool":"pen","color":"#000","width":2,"pts":[5]},
              {"type":"stroke","tool":"pen","color":"#000","width":2,"pts":{}},
              {"type":"shape","kind":"star","x1":0,"y1":0,"x2":5,"y2":5,"color":"#000"},
              {"type":"text","x":1,"y":1,"text":"no colour","size":10},
              {"type":"text","x":1,"y":1,"text":"bad colour","size":10,"color":"#12345"},
              {"type":"note","x":"one","y":1,"color":"#000"},
              {"type":"image","x":0,"y":0},
              {"color":"#000"},
              42,
              "text",
              {"type":"text","x":1,"y":1,"text":"ok","size":10,"color":"#000"}
            ]}
            """;

        var back = BoardFiles.Open(Json);

        Assert.Equal("ok", Assert.IsType<TextObject>(Assert.Single(back.Objects)).Text);
        Assert.Equal(16, back.SkippedObjects);
    }

    [Theory]
    [InlineData("""{"format":"something-else"}""")]
    [InlineData("""{"objs":[]}""")]
    [InlineData("""{"format":7}""")]
    [InlineData("not json at all")]
    [InlineData("[1,2,3]")]
    [InlineData("")]
    [InlineData("""{"format":"local-whiteboard","objs":[{"type":"text","x":1,""")]
    [InlineData("""{"format":"local-whiteboard","view":[1,2""")]
    public void Files_that_are_not_boards_are_refused_with_a_format_error(string content)
    {
        Assert.Throws<FormatException>(() => BoardFiles.Open(content));
    }

    [Fact]
    public void A_file_nested_deeper_than_any_board_is_refused()
    {
        var deep = new string('[', 40) + new string(']', 40);

        Assert.Throws<FormatException>(() => BoardFiles.Open("{\"format\":\"local-whiteboard\",\"future\":" + deep + "}"));
    }

    [Fact]
    public void A_note_picture_stroke_or_shape_with_values_left_out_gets_the_defaults()
    {
        const string Json = """
            {"format":"local-whiteboard","objs":[
              {"type":"note","x":1,"y":2,"color":"#fff2a8"},
              {"type":"image","aid":"a","x":0,"y":0},
              {"type":"stroke","color":"#000","pts":[[1,2]]},
              {"type":"shape","kind":"line","x1":0,"y1":0,"x2":5,"y2":5,"color":"#000"},
              {"type":"text","x":1,"y":2,"color":"#000"}
            ]}
            """;

        var back = BoardFiles.OpenObjects(Json);

        var note = Assert.IsType<NoteObject>(back[0]);
        Assert.Equal((180f, 180f, 18f, string.Empty), (note.Frame.Width, note.Frame.Height, note.FontSize, note.Text));
        var picture = Assert.IsType<PictureObject>(back[1]);
        Assert.Equal((100f, 100f), (picture.Frame.Width, picture.Frame.Height));
        var stroke = Assert.IsType<StrokeObject>(back[2]);
        Assert.Equal((StrokeTool.Pen, 4f, false, new PenPoint(1, 2, 0.5f)), (stroke.Tool, stroke.Width, stroke.PressureSensitive, stroke.Points[0]));
        var shape = Assert.IsAssignableFrom<SpanObject>(back[3]);
        Assert.Equal((4f, false), (shape.Width, shape.Fill));
        var text = Assert.IsType<TextObject>(back[4]);
        Assert.Equal((18f, string.Empty), (text.Size, text.Text));
    }

    [Theory]
    [InlineData("[[1,2],[3,{\"a\":[1,[2]]},5],[6,7]]")]
    [InlineData("[[1,2],[3,[4,[5]],6]]")]
    [InlineData("[[1,\"two\",[3],{}],[6,7]]")]
    [InlineData("[[1,2],null,[6,7]]")]
    [InlineData("[[1,2],{\"x\":[1,2]}]")]
    public void A_damaged_pen_point_spoils_its_stroke_but_not_what_comes_after_it(string points)
    {
        var json = BoardFiles.HandWritten(
            "{\"type\":\"stroke\",\"color\":\"#000\",\"pts\":" + points + ",\"after\":{\"pts\":[1]}}," +
            "{\"type\":\"text\",\"x\":1,\"y\":1,\"text\":\"next\",\"color\":\"#000\"}");

        var back = BoardFiles.Open(json);

        Assert.Equal(1, back.SkippedObjects);
        Assert.Equal("next", Assert.IsType<TextObject>(Assert.Single(back.Objects)).Text);
    }

    [Theory]
    [InlineData("#-1-1-1")]
    [InlineData("#12345")]
    [InlineData("#zzzzzz")]
    public void An_object_with_a_colour_that_cannot_be_read_is_skipped_alone(string colour)
    {
        var json = BoardFiles.HandWritten(
            "{\"type\":\"text\",\"x\":1,\"y\":1,\"text\":\"bad\",\"color\":\"" + colour + "\"}," +
            "{\"type\":\"text\",\"x\":1,\"y\":1,\"text\":\"good\",\"color\":\" abc \"}");

        var back = BoardFiles.Open(json);

        Assert.Equal(1, back.SkippedObjects);
        Assert.Equal(new Rgb(0xaa, 0xbb, 0xcc), Assert.IsType<TextObject>(Assert.Single(back.Objects)).Color);
    }

    [Fact]
    public void An_object_whose_text_is_not_valid_utf8_is_skipped_alone()
    {
        var back = OpenWithBadBytes(
            "{\"format\":\"local-whiteboard\",\"objs\":[{\"type\":\"text\",\"x\":1,\"y\":1,\"color\":\"#000\",\"text\":\"",
            "\"},{\"type\":\"text\",\"x\":1,\"y\":1,\"text\":\"next\",\"color\":\"#000\"}]}");

        Assert.Equal(1, back.SkippedObjects);
        Assert.Equal("next", Assert.IsType<TextObject>(Assert.Single(back.Objects)).Text);
    }

    [Theory]
    [InlineData("{\"format\":\"local-whiteboard\",\"objs\":[{\"type\":\"text\",\"x\":1,\"y\":1,\"text\":\"kept\",\"color\":\"#000\",\"later\":\"", "\"}]}")]
    [InlineData("{\"format\":\"local-whiteboard\",\"objs\":[{\"type\":\"text\",\"x\":1,\"y\":1,\"text\":\"kept\",\"color\":\"#000\",\"", "\":[1,{}]}]}")]
    public void Bytes_that_are_not_valid_utf8_where_nothing_is_read_do_not_spoil_the_object(string before, string after)
    {
        var back = OpenWithBadBytes(before, after);

        Assert.Equal("kept", Assert.IsType<TextObject>(Assert.Single(back.Objects)).Text);
    }

    [Theory]
    [InlineData("{\"format\":\"local-whiteboard\",\"bg\":\"", "\"}")]
    [InlineData("{\"format\":\"local-whiteboard\",\"assets\":{\"a\":\"", "\"}}")]
    public void A_setting_or_picture_that_is_not_valid_utf8_is_refused_with_a_format_error(string before, string after)
    {
        Assert.Throws<FormatException>(() => OpenWithBadBytes(before, after));
    }

    [Fact]
    public void Of_two_point_lists_in_one_stroke_the_last_counts()
    {
        var json = BoardFiles.HandWritten(
            "{\"type\":\"stroke\",\"color\":\"#000\",\"pts\":[[1,2]],\"pts\":[[3,4]]}," +
            "{\"type\":\"stroke\",\"color\":\"#000\",\"pts\":[[1,2]],\"pts\":5}");

        var back = BoardFiles.Open(json);

        Assert.Equal(new PenPoint(3, 4, 0.5f), Assert.IsType<StrokeObject>(Assert.Single(back.Objects)).Points[0]);
        Assert.Equal(1, back.SkippedObjects);
    }

    [Fact]
    public void A_pen_point_with_more_than_three_numbers_keeps_the_first_three()
    {
        var back = BoardFiles.OpenObjects(BoardFiles.HandWritten("""{"type":"stroke","color":"#000","pts":[[1,2,0.25,9,9]]}"""));

        Assert.Equal(new PenPoint(1, 2, 0.25f), Assert.IsType<StrokeObject>(back[0]).Points[0]);
    }

    [Theory]
    [InlineData("\"tool\":\"Highlighter\"", StrokeTool.Highlighter)]
    [InlineData("\"tool\":\"crayon\"", StrokeTool.Pen)]
    [InlineData("\"tool\":3", StrokeTool.Pen)]
    public void A_stroke_tool_is_read_in_any_case_and_an_unknown_one_is_a_pen(string property, StrokeTool expected)
    {
        var back = BoardFiles.OpenObjects(BoardFiles.HandWritten("{\"type\":\"stroke\",\"color\":\"#000\",\"pts\":[[1,2]]," + property + "}"));

        Assert.Equal(expected, Assert.IsType<StrokeObject>(back[0]).Tool);
    }

    [Fact]
    public void A_fill_written_as_text_counts_as_filled_when_it_is_not_empty()
    {
        const string Shape = "{\"type\":\"shape\",\"kind\":\"rect\",\"x1\":0,\"y1\":0,\"x2\":5,\"y2\":5,\"color\":\"#000\",\"width\":2,";
        var back = BoardFiles.OpenObjects(BoardFiles.HandWritten(Shape + "\"fill\":\"yes\"}," + Shape + "\"fill\":\"\"}," + Shape + "\"fill\":1}"));

        Assert.Equal([true, false, false], back.Select(shape => ((SpanObject)shape).Fill));
    }

    [Fact]
    public void A_picture_that_is_not_valid_base64_or_not_a_data_url_is_left_out_without_spoiling_the_rest()
    {
        const string Json = """
            {"format":"local-whiteboard","objs":[],"assets":{
              "bad64":"data:image/png;base64,@@@@","nodata":"https://example.com/x.png","nocomma":"data:image/png",
              "number":5,"nested":{"a":[1]},"good":"data:image/png;base64,iVBORw0KGgo="}}
            """;

        var back = BoardFiles.Open(Json);

        Assert.Equal(["good"], back.Assets.Keys);
    }

    [Theory]
    [InlineData("500", BoardView.MaxScale)]
    [InlineData("0.0001", BoardView.MinScale)]
    [InlineData("-3", BoardView.MinScale)]
    [InlineData("\"big\"", 1f)]
    public void A_view_scale_outside_the_allowed_range_is_pulled_back_into_it(string scale, float expected)
    {
        Assert.Equal(expected, BoardFiles.Open("{\"format\":\"local-whiteboard\",\"view\":{\"tx\":0,\"ty\":0,\"s\":" + scale + "}}").View.Scale);
    }

    [Fact]
    public void A_file_without_settings_opens_with_the_defaults()
    {
        var back = BoardFiles.Open("""{"format":"local-whiteboard","view":5,"objs":{},"assets":[1],"bg":3,"dark":"yes","sourceFile":1,"unsaved":"no"}""");

        Assert.Equal((BoardView.Default, BoardLook.Default, null, null), (back.View, back.Look, back.SourceFile, back.Unsaved));
        Assert.Empty(back.Objects);
        Assert.Empty(back.Assets);
    }

    [Fact]
    public void Things_this_version_does_not_know_about_are_ignored()
    {
        const string Json = """{"format":"local-whiteboard","future":{"a":[1,2,{"b":3}]},"objs":[{"type":"text","x":1,"y":1,"text":"ok","size":10,"color":"#000","later":[1]}],"bg":"lines"}""";

        var back = BoardFiles.Open(Json);

        Assert.Single(back.Objects);
        Assert.Equal("lines", back.Look.Background);
    }

    [Theory]
    [InlineData("3")]
    [InlineData("2.5")]
    [InlineData("1e400")]
    public void A_version_number_above_the_newest_understood_marks_the_board_as_from_a_newer_version(string version)
    {
        Assert.True(OpenWithVersion(version).SavedByNewerVersion);
    }

    [Theory]
    [InlineData("2")]
    [InlineData("1")]
    [InlineData("0")]
    [InlineData("\"3\"")]
    [InlineData("null")]
    [InlineData("[3]")]
    public void Any_other_version_value_does_not_mark_the_board_and_the_rest_of_the_file_is_read(string version)
    {
        var back = OpenWithVersion(version);

        Assert.False(back.SavedByNewerVersion);
        Assert.Equal("lines", back.Look.Background);
    }

    [Fact]
    public void The_mark_of_a_newer_version_is_kept_by_its_own_key_beside_the_version_of_the_layout_written()
    {
        var json = BoardFiles.Save(OpenWithVersion("7"));

        Assert.Contains("\"version\": 1,", json, StringComparison.Ordinal);
        Assert.True(BoardFiles.Open(json).SavedByNewerVersion);
    }

    private static BoardDocument OpenWithVersion(string version) =>
        BoardFiles.Open("{\"format\":\"local-whiteboard\",\"version\":" + version + ",\"bg\":\"lines\"}");

    /// <summary>Opens a file whose bytes are the two texts with a broken UTF-8 sequence between them.</summary>
    private static BoardDocument OpenWithBadBytes(string before, string after) =>
        BoardFiles.Reader.Read(new ReadOnlyMemory<byte>([.. Encoding.UTF8.GetBytes(before), 0xC3, 0x28, .. Encoding.UTF8.GetBytes(after)]));
}
