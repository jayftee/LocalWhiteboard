using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tests.Support;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>
/// Which shortcuts the window passes on unhandled: the plain keys that pick a tool or toggle something, Escape
/// and the bare brackets. Ctrl chords, Space, Delete, F2 and the arrows are marked handled, and so is every key the edit box
/// takes.
/// </summary>
public sealed class KeyPassingOnTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Theory]
    [InlineData(Key.Escape)]
    [InlineData(Key.OpenBracket)]
    [InlineData(Key.CloseBracket)]
    [InlineData(Key.V)]
    [InlineData(Key.Q)]
    [InlineData(Key.H)]
    [InlineData(Key.P)]
    [InlineData(Key.N)]
    [InlineData(Key.L)]
    [InlineData(Key.E)]
    [InlineData(Key.S)]
    [InlineData(Key.T)]
    [InlineData(Key.M)]
    [InlineData(Key.I)]
    [InlineData(Key.G)]
    [InlineData(Key.R)]
    public void A_plain_key_that_picks_a_tool_or_toggles_or_is_Escape_or_a_bracket_is_passed_on(Key key)
    {
        Assert.True(_harness.Session.PassesKeyOn(new KeyInput(key)));
    }

    [Theory]
    [InlineData(Key.Space, Modifiers.None)]
    [InlineData(Key.Delete, Modifiers.None)]
    [InlineData(Key.Backspace, Modifiers.None)]
    [InlineData(Key.F2, Modifiers.None)]
    [InlineData(Key.Left, Modifiers.None)]
    [InlineData(Key.Down, Modifiers.Shift)]
    [InlineData(Key.CloseBracket, Modifiers.Control)]
    [InlineData(Key.OpenBracket, Modifiers.Control)]
    [InlineData(Key.Z, Modifiers.Control)]
    [InlineData(Key.S, Modifiers.Control | Modifiers.Shift)]
    [InlineData(Key.Other, Modifiers.None)]
    public void Other_keys_are_not_passed_on(Key key, Modifiers modifiers)
    {
        Assert.False(_harness.Session.PassesKeyOn(new KeyInput(key, modifiers)));
    }

    [Fact]
    public void A_tool_key_with_Shift_is_passed_on_like_the_plain_key_it_runs()
    {
        Assert.True(_harness.Session.PassesKeyOn(new KeyInput(Key.V, Modifiers.Shift)));
    }

    [Fact]
    public void A_passed_on_shortcut_still_runs_but_is_not_marked_handled()
    {
        _harness.SelectOnNewBoard(Specimens.Make("note"));

        var handled = _harness.Session.KeyDownMarksHandled(new KeyInput(Key.Escape));

        Assert.False(handled);
        Assert.Empty(_harness.Session.Selection);
    }

    [Fact]
    public void Any_other_shortcut_is_marked_handled_and_a_key_with_no_shortcut_is_not()
    {
        Assert.True(_harness.Session.KeyDownMarksHandled(new KeyInput(Key.Delete)));
        Assert.False(_harness.Session.KeyDownMarksHandled(new KeyInput(Key.Other)));
    }

    [Fact]
    public void While_a_text_is_being_edited_Escape_is_handled_by_the_edit_box()
    {
        _harness.EditOnNewBoard(Specimens.Make("note"));

        Assert.False(_harness.Session.PassesKeyOn(new KeyInput(Key.Escape)));
    }
}
