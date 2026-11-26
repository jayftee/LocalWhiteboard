using System.Text;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Persistence.Tests.Support;

namespace LocalWhiteboard.Persistence.Tests;

/// <summary>The snap to grid setting in the file: written only when on, and read only when it says true.</summary>
public sealed class BoardFileSnapTests
{
    [Fact]
    public void Snap_on_is_saved_and_comes_back_on()
    {
        var json = BoardFiles.Save(With(new BoardLook("grid", Dark: true, Snap: true), TestBoards.Dot()));

        var back = BoardFiles.Open(json);

        Assert.Contains("\"snap\": true", json, StringComparison.Ordinal);
        Assert.Equal(new BoardLook("grid", Dark: true, Snap: true), back.Look);
        Assert.Single(back.Objects);
    }

    [Fact]
    public void Snap_off_is_not_written_at_all_and_an_older_file_without_it_opens_with_it_off()
    {
        var json = BoardFiles.Save(With(BoardLook.Default));

        Assert.DoesNotContain("snap", json, StringComparison.Ordinal);
        Assert.False(BoardFiles.Open(json).Look.Snap);
        Assert.False(BoardFiles.Open("""{"format":"local-whiteboard","objs":[]}""").Look.Snap);
    }

    [Fact]
    public void A_file_written_by_hand_snaps_when_it_says_true()
    {
        Assert.True(BoardFiles.Open("""{"format":"local-whiteboard","objs":[],"snap":true}""").Look.Snap);
    }

    [Theory]
    [InlineData("false")]
    [InlineData("\"yes\"")]
    [InlineData("1")]
    [InlineData("null")]
    [InlineData("{}")]
    public void A_file_written_by_hand_does_not_snap_when_it_says_anything_else(string value)
    {
        var json = "{\"format\":\"local-whiteboard\",\"objs\":[],\"snap\":" + value + "}";

        Assert.False(BoardFiles.Open(json).Look.Snap);
    }

    [Fact]
    public void The_streamed_file_and_the_text_form_agree_and_the_setting_survives_saving_again()
    {
        var document = With(new BoardLook("lines", Snap: true), TestBoards.Dot()) with { View = new BoardView(1, 2, 3) };
        using var stream = new MemoryStream();
        BoardFileWriter.Write(stream, document);
        var streamed = Encoding.UTF8.GetString(stream.ToArray());

        Assert.Equal(BoardFiles.Save(document), streamed);

        var back = BoardFiles.Open(streamed);
        var again = BoardFiles.Save(With(back.Look, [.. back.Objects]));
        Assert.True(BoardFiles.Open(again).Look.Snap);
    }

    [Fact]
    public void The_autosaves_session_details_and_the_snap_setting_do_not_disturb_each_other()
    {
        var autosave = With(new BoardLook("dots", Snap: true), TestBoards.Dot()) with { SourceFile = @"C:\Boards\a.localwhiteboard", Unsaved = true };

        var back = BoardFiles.Open(BoardFiles.Save(autosave));

        Assert.True(back.Look.Snap);
        Assert.Equal((@"C:\Boards\a.localwhiteboard", true), (back.SourceFile, back.Unsaved));
    }

    private static BoardDocument With(BoardLook look, params BoardObject[] objects) => new(objects, TestBoards.NoAssets) { Look = look };
}
