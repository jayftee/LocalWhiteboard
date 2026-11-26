using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Editing;

/// <summary>
/// An edit is written to the board as one undo step when it ends. An empty new text is dropped and emptying a text deletes
/// it, but a note is kept even when empty.
/// </summary>
public sealed class CommitTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\r\n\t")]
    public void A_new_text_left_empty_or_blank_is_discarded_with_no_undo_step(string typed)
    {
        _harness.Session.SetTool(TextTool.Instance);
        _harness.Click(100, 100);

        _harness.Session.TextEdit.Type(typed);
        _harness.Session.TextEdit.Commit();

        Assert.Empty(_harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void A_new_note_left_empty_is_kept()
    {
        _harness.Session.SetTool(NoteTool.Instance);
        _harness.Click(300, 300);

        _harness.Session.TextEdit.Commit();

        var note = Assert.IsType<NoteObject>(Assert.Single(_harness.Session.Board.Objects));
        Assert.Equal(string.Empty, note.Text);
    }

    [Fact]
    public void A_new_text_is_added_as_one_undo_step()
    {
        _harness.Session.SetTool(TextTool.Instance);
        _harness.Click(100, 100);
        _harness.Session.TextEdit.Type("h");
        _harness.Session.TextEdit.Type("hi");

        _harness.Session.TextEdit.Commit();
        _harness.Session.Board.Undo();

        Assert.Empty(_harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void Emptying_an_existing_text_deletes_it_as_one_undo_step()
    {
        var text = _harness.EditOnNewBoard(Specimens.Make("text"));

        _harness.Session.TextEdit.Type(" ");
        _harness.Session.TextEdit.Commit();

        Assert.Empty(_harness.Session.Board.Objects);
        _harness.Session.Board.Undo();
        Assert.Equal(text.Id, Assert.Single(_harness.Session.Board.Objects).Id);
    }

    [Fact]
    public void Emptying_an_existing_note_keeps_it_empty()
    {
        var note = _harness.EditOnNewBoard(Specimens.Make("note"));

        _harness.Session.TextEdit.Type(string.Empty);
        _harness.Session.TextEdit.Commit();

        var kept = Assert.IsType<NoteObject>(Assert.Single(_harness.Session.Board.Objects));
        Assert.Equal(note.Id, kept.Id);
        Assert.Equal(string.Empty, kept.Text);
    }

    [Theory]
    [InlineData("text")]
    [InlineData("note")]
    public void Retyping_an_existing_text_or_note_keeps_its_id_and_place_and_is_one_undo_step(string kind)
    {
        var original = _harness.EditOnNewBoard(Specimens.Make(kind));

        _harness.Session.TextEdit.Type("changed");
        _harness.Session.TextEdit.Commit();

        var changed = Assert.Single(_harness.Session.Board.Objects);
        Assert.Equal(original.Id, changed.Id);
        Assert.Equal("changed", TextOf(changed));
        Assert.Equal(original.Frame.X, changed.Frame.X);
        Assert.Equal(original.Frame.Y, changed.Frame.Y);
        _harness.Session.Board.Undo();
        Assert.Same(original, Assert.Single(_harness.Session.Board.Objects));
    }

    [Fact]
    public void An_edit_that_changes_nothing_adds_no_undo_step()
    {
        _harness.EditOnNewBoard(Specimens.Make("text"));

        _harness.Session.TextEdit.Type("typed");
        _harness.Session.TextEdit.Type(TextOf(Specimens.Make("text")));
        _harness.Session.TextEdit.Commit();

        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void Committing_with_no_edit_open_does_nothing()
    {
        _harness.Session.TextEdit.Commit();
        _harness.Session.TextEdit.Type("ignored");

        Assert.Empty(_harness.Session.Board.Objects);
        Assert.False(_harness.Session.TextEdit.IsOpen);
    }

    [Fact]
    public void A_rotated_text_that_grows_keeps_its_top_left_corner_on_the_board()
    {
        var original = (TextObject)_harness.EditOnNewBoard(Specimens.Make("text", MathF.PI / 6));
        var corner = GeometryMath.Rotate((original.X, original.Y), original.Middle, original.Angle);

        _harness.Session.TextEdit.Type(original.Text + " and a good deal more");
        _harness.Session.TextEdit.Commit();

        var grown = Assert.IsType<TextObject>(Assert.Single(_harness.Session.Board.Objects));
        Near.Point(corner, GeometryMath.Rotate((grown.X, grown.Y), grown.Middle, grown.Angle));
    }

    private static string TextOf(BoardObject boardObject) => boardObject switch
    {
        TextObject words => words.Text,
        NoteObject note => note.Text,
        _ => throw new ArgumentException("not a text or note", nameof(boardObject)),
    };
}
