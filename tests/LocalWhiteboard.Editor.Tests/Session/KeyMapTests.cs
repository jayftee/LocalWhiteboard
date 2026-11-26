using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>
/// The keyboard shortcuts wired so far: the tool keys, Space and Ctrl+0. Only Ctrl and Shift tell chords apart, and Shift is
/// ignored on a chord that has no Shift command of its own.
/// </summary>
public sealed class KeyMapTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public KeyMapTests() => _harness.Session.SetTool(new RecordingTool());

    public void Dispose() => _harness.Dispose();

    [Theory]
    [InlineData(Modifiers.None)]
    [InlineData(Modifiers.Shift)]
    [InlineData(Modifiers.Alt)]
    public void H_picks_the_Pan_tool(Modifiers modifiers)
    {
        var handled = _harness.Session.KeyDown(new KeyInput(Key.H, modifiers));

        Assert.True(handled);
        Assert.Same(PanTool.Instance, _harness.Session.ActiveTool);
    }

    [Theory]
    [InlineData(Key.P, "Pen")]
    [InlineData(Key.N, "Pencil")]
    [InlineData(Key.L, "Highlighter")]
    [InlineData(Key.E, "Eraser")]
    public void The_ink_and_eraser_keys_pick_their_tools(Key key, string toolName)
    {
        ITool expected = toolName switch
        {
            "Pen" => InkTool.Pen,
            "Pencil" => InkTool.Pencil,
            "Highlighter" => InkTool.Highlighter,
            _ => EraserTool.Instance,
        };

        Assert.True(_harness.Session.KeyDown(new KeyInput(key)));
        Assert.Same(expected, _harness.Session.ActiveTool);
    }

    [Fact]
    public void S_picks_the_Shape_tool()
    {
        Assert.True(_harness.Session.KeyDown(new KeyInput(Key.S)));
        Assert.Same(ShapeTool.Instance, _harness.Session.ActiveTool);
    }

    [Fact]
    public void G_turns_snap_to_grid_on_then_off_and_tells_the_panels()
    {
        Assert.False(_harness.Session.SnapToGrid);
        _harness.ForgetEvents();

        Assert.True(_harness.Session.KeyDown(new KeyInput(Key.G)));
        Assert.True(_harness.Session.SnapToGrid);
        Assert.Equal(1, _harness.PanelChanges);

        _harness.Session.KeyDown(new KeyInput(Key.G));
        Assert.False(_harness.Session.SnapToGrid);
        Assert.Equal(2, _harness.PanelChanges);
    }

    [Fact]
    public void Ctrl_H_is_not_a_shortcut()
    {
        var tool = _harness.Session.ActiveTool;

        var handled = _harness.Session.KeyDown(new KeyInput(Key.H, Modifiers.Control));

        Assert.False(handled);
        Assert.Same(tool, _harness.Session.ActiveTool);
    }

    [Theory]
    [InlineData(Modifiers.Control)]
    [InlineData(Modifiers.Control | Modifiers.Shift)]
    public void Ctrl_0_goes_back_to_100_percent(Modifiers modifiers)
    {
        _harness.Session.Viewport.ZoomIn();

        var handled = _harness.Session.KeyDown(new KeyInput(Key.Number0, modifiers));

        Assert.True(handled);
        Assert.Equal(100, _harness.Session.Viewport.ZoomPercent);
    }

    [Fact]
    public void A_key_with_no_shortcut_is_not_handled()
    {
        Assert.False(_harness.Session.KeyDown(new KeyInput(Key.Other)));
        Assert.False(_harness.Session.KeyUp(new KeyInput(Key.H)));
    }

    [Fact]
    public void Space_is_handled_going_down_and_coming_up()
    {
        Assert.True(_harness.Session.KeyDown(new KeyInput(Key.Space)));
        Assert.True(_harness.Session.KeyUp(new KeyInput(Key.Space, Modifiers.Control)));
    }
}
