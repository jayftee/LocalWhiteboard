using System.Text.RegularExpressions;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Persistence.Tests.Support;

namespace LocalWhiteboard.Persistence.Tests;

/// <summary>A text's wrap width and the style of texts and notes, in the file.</summary>
public sealed class BoardFileTextTests
{
    private static readonly TextStyle _everything = new(Bold: true, Italic: true, Underline: true, Align: TextAlign.Right);

    public static TheoryData<string, TextStyle> HandWrittenStyles => new()
    {
        { "\"bold\":true,\"italic\":true", new TextStyle(Bold: true, Italic: true) },
        { "\"underline\":true,\"align\":\"right\"", new TextStyle(Underline: true, Align: TextAlign.Right) },
        { "\"align\":\"centre\"", default },
        { "\"align\":\"left\"", default },
        { "\"align\":5,\"bold\":\"yes\",\"italic\":null", default },
        { "\"bold\":false", default },
        { "\"other\":1", default },
    };

    public static TheoryData<TextStyle> EveryStyle()
    {
        var data = new TheoryData<TextStyle>();
        foreach (var bold in new[] { false, true })
        {
            foreach (var italic in new[] { false, true })
            {
                foreach (var underline in new[] { false, true })
                {
                    foreach (var align in Enum.GetValues<TextAlign>())
                    {
                        data.Add(new TextStyle(bold, italic, underline, align));
                    }
                }
            }
        }

        return data;
    }

    [Fact]
    public void A_wrapped_text_is_saved_with_its_width_and_comes_back_wrapped()
    {
        var wrapped = Specimens.Make("wrapped text", 0.6f);
        var json = BoardFiles.Save(wrapped);

        var back = Assert.IsType<TextObject>(Assert.Single(BoardFiles.OpenObjects(json)));

        Assert.Matches(new Regex("\"w\": 130[,\\r\\n]"), json);
        Assert.Equal(130f, back.WrapWidth);
        Near.Box(wrapped.Frame, back.Frame);
        Assert.Equal(0.6f, back.Angle, 1e-5f);
    }

    [Fact]
    public void Unwrapped_text_is_written_with_no_width()
    {
        var json = BoardFiles.Save(Specimens.Make("text"));

        Assert.DoesNotContain("\"w\"", json, StringComparison.Ordinal);
        Assert.False(Assert.IsType<TextObject>(Assert.Single(BoardFiles.OpenObjects(json))).IsWrapped);
    }

    [Theory]
    [InlineData("\"w\":80", 80f)]
    [InlineData("\"w\":5", TextObject.MinWrapWidth)]
    [InlineData("\"w\":0", 0f)]
    [InlineData("\"w\":-30", 0f)]
    [InlineData("\"w\":1e300", 0f)]
    [InlineData("\"w\":\"wide\"", 0f)]
    [InlineData("\"w\":null", 0f)]
    [InlineData("\"other\":1", 0f)]
    public void A_text_with_a_width_that_is_missing_or_unreadable_is_unwrapped_and_still_opens(string property, float expected)
    {
        var json = BoardFiles.HandWritten("{\"type\":\"text\",\"x\":1,\"y\":2,\"text\":\"hello there\",\"size\":20,\"color\":\"#000\"," + property + "}");

        var back = BoardFiles.Open(json);

        Assert.Equal(0, back.SkippedObjects);
        Assert.Equal(expected, Assert.IsType<TextObject>(Assert.Single(back.Objects)).WrapWidth);
    }

    [Fact]
    public void Saving_wrapped_text_again_gives_the_same_file()
    {
        var first = BoardFiles.Save(Specimens.Make("wrapped text", 0.4f), Specimens.Make("text"));
        var second = BoardFiles.Save([.. BoardFiles.OpenObjects(first)]);

        Assert.Equal(BoardFiles.WithoutIds(first), BoardFiles.WithoutIds(second));
    }

    [Fact]
    public void A_width_in_a_notes_entry_is_the_notes_width_and_is_not_confused_with_a_texts()
    {
        var note = new NoteObject("n", new Bounds(0, 0, 100, 60), new NoteAppearance(TestColors.Yellow));

        var back = BoardFiles.OpenObjects(BoardFiles.Save(note, Specimens.Make("wrapped text")));

        Assert.Equal(100f, Assert.IsType<NoteObject>(back[0]).Frame.Width);
        Assert.Equal(130f, Assert.IsType<TextObject>(back[1]).WrapWidth);
    }

    [Theory]
    [MemberData(nameof(EveryStyle))]
    public void Every_combination_of_style_comes_back_from_the_file_for_text_and_for_a_note(TextStyle style)
    {
        var back = BoardFiles.OpenObjects(BoardFiles.Save(TextIn(style), NoteIn(style)));

        Assert.Equal(style, Assert.IsType<TextObject>(back[0]).Style);
        Assert.Equal(style, Assert.IsType<NoteObject>(back[1]).Style);
    }

    [Fact]
    public void Plain_text_and_plain_notes_add_nothing_to_the_file()
    {
        var json = BoardFiles.Save(TextIn(default), NoteIn(default));

        foreach (var key in new[] { "bold", "italic", "underline", "align" })
        {
            Assert.DoesNotContain($"\"{key}\"", json, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Only_what_is_on_is_written_true_flags_and_an_alignment_that_is_not_left()
    {
        var json = BoardFiles.Save(TextIn(new TextStyle(Bold: true, Align: TextAlign.Center)));

        Assert.Contains("\"bold\": true", json, StringComparison.Ordinal);
        Assert.Contains("\"align\": \"center\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"italic\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"underline\"", json, StringComparison.Ordinal);
        Assert.DoesNotMatch(new Regex("\"(bold|italic|underline)\": false"), json);
        Assert.Contains("\"align\": \"right\"", BoardFiles.Save(NoteIn(new TextStyle(Align: TextAlign.Right))), StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(HandWrittenStyles))]
    public void A_file_written_by_hand_gives_the_style_it_says_and_anything_unreadable_means_plain(string properties, TextStyle expected)
    {
        var json = BoardFiles.HandWritten(
            "{\"type\":\"text\",\"x\":1,\"y\":2,\"text\":\"hi\",\"size\":20,\"color\":\"#000\"," + properties + "}," +
            "{\"type\":\"note\",\"x\":1,\"y\":2,\"w\":50,\"h\":50,\"text\":\"hi\",\"size\":18,\"color\":\"#fff2a8\"," + properties + "}");

        var back = BoardFiles.Open(json);

        Assert.Equal(0, back.SkippedObjects);
        Assert.Equal(expected, back.Objects[0].TextStyle);
        Assert.Equal(expected, back.Objects[1].TextStyle);
    }

    [Fact]
    public void Style_wrap_width_and_angle_all_come_back_together_and_saving_again_gives_the_same_file()
    {
        var everything = new TextObject(new TextBlock("a good deal of words to wrap", 5, 6, 140f), new TextAppearance(TestColors.Red, 22, _everything), FakeTextMeasurer.Instance, null, 0.7f);

        var first = BoardFiles.Save(everything);
        var back = Assert.IsType<TextObject>(Assert.Single(BoardFiles.OpenObjects(first)));
        var second = BoardFiles.Save(back);

        Assert.Equal((_everything, 140f), (back.Style, back.WrapWidth));
        Assert.Equal(0.7f, back.Angle, 1e-5f);
        Near.Box(everything.Frame, back.Frame);
        Assert.Equal(BoardFiles.WithoutIds(first), BoardFiles.WithoutIds(second));
    }

    [Fact]
    public void A_bold_texts_frame_is_still_bold_wide_after_the_file_is_reopened()
    {
        var bold = TextIn(new TextStyle(Bold: true));

        var back = Assert.IsType<TextObject>(Assert.Single(BoardFiles.OpenObjects(BoardFiles.Save(bold))));

        Assert.True(back.Frame.Width > TextIn(default).Frame.Width);
        Assert.Equal(bold.Frame.Width, back.Frame.Width);
    }

    [Fact]
    public void Texts_are_measured_by_the_measurer_the_reader_was_given()
    {
        var wideReader = new BoardFileReader(new FakeTextMeasurer(characterWidth: 1f));
        var json = BoardFiles.Save(TextIn(default));

        var narrow = BoardFiles.OpenObjects(json)[0];
        var wide = wideReader.Read(json).Objects[0];

        Assert.True(wide.Frame.Width > narrow.Frame.Width);
    }

    private static TextObject TextIn(TextStyle style) => new(new TextBlock(Specimens.ShortWords, 10, 20), new TextAppearance(TestColors.Red, 20, style), FakeTextMeasurer.Instance);

    private static NoteObject NoteIn(TextStyle style) => new("note", new Bounds(3, 4, 100, 60), new NoteAppearance(TestColors.Yellow, 18f, style));
}
