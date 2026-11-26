using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;
using LocalWhiteboard.Editor.Viewing;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>What the session tells the window: redraw, panel state, and notices through the one notifier.</summary>
public sealed class SessionEventTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void Switching_tool_updates_the_panels_and_the_canvas()
    {
        var tool = new RecordingTool();
        _harness.ForgetEvents();

        _harness.Session.SetTool(tool);

        Assert.Same(tool, _harness.Session.ActiveTool);
        Assert.Equal(1, _harness.PanelChanges);
        Assert.Equal(1, _harness.Redraws);
    }

    [Fact]
    public void Switching_to_a_tool_that_clears_the_selection_clears_it()
    {
        var dot = TestBoards.Dot();
        _harness.Session.Board.Add(dot);
        _harness.Session.Selection.Add(dot.Id);

        _harness.Session.SetTool(new RecordingTool(clearsSelection: true));

        Assert.Empty(_harness.Session.Selection);
    }

    [Fact]
    public void Switching_to_a_tool_that_keeps_the_selection_keeps_it()
    {
        var dot = TestBoards.Dot();
        _harness.Session.Board.Add(dot);
        _harness.Session.Selection.Add(dot.Id);

        _harness.Session.SetTool(new RecordingTool(clearsSelection: false));

        Assert.True(_harness.Session.Selection.Contains(dot.Id));
        Assert.Single(_harness.Session.Selection);
    }

    [Fact]
    public void An_object_that_leaves_the_board_leaves_the_selection()
    {
        var kept = TestBoards.Dot();
        var undone = TestBoards.Dot(5, 5);
        _harness.Session.Board.Add(kept);
        _harness.Session.Board.Add(undone);
        _harness.Session.Selection.Add(kept.Id);
        _harness.Session.Selection.Add(undone.Id);

        _harness.Session.Board.Undo();

        Assert.Equal([kept.Id], _harness.Session.Selection);
    }

    [Fact]
    public void A_change_to_the_board_updates_the_panels_and_the_canvas()
    {
        _harness.ForgetEvents();

        _harness.Session.Board.Add(TestBoards.Dot());

        Assert.Equal(1, _harness.PanelChanges);
        Assert.Equal(1, _harness.Redraws);
    }

    [Fact]
    public void A_change_to_the_view_updates_the_zoom_label_and_the_canvas()
    {
        _harness.ForgetEvents();

        _harness.Session.Wheel(new WheelInput((400f, 300f), 120, IsHorizontal: false, Modifiers.None));

        Assert.Equal(1, _harness.PanelChanges);
        Assert.Equal(1, _harness.Redraws);
        Assert.NotEqual(100, _harness.Session.Viewport.ZoomPercent);
    }

    [Fact]
    public void A_crowded_board_is_redrawn_in_full_detail_once_the_view_stops()
    {
        _harness.Session.Board.Reset(TestBoards.Dots(LevelOfDetail.CrowdedFrom + 1), TestBoards.NoAssets);
        _harness.Session.ResetZoom();
        _harness.ForgetEvents();

        _harness.Clock.Advance(LevelOfDetail.RefineAfter);

        Assert.Equal(1, _harness.Redraws);
    }

    [Fact]
    public void A_board_too_small_to_be_drawn_coarse_gets_no_extra_redraw()
    {
        _harness.Session.Board.Reset(TestBoards.Dots(LevelOfDetail.CrowdedFrom), TestBoards.NoAssets);
        _harness.Session.ResetZoom();
        _harness.ForgetEvents();

        _harness.Clock.Advance(LevelOfDetail.RefineAfter);

        Assert.Equal(0, _harness.Redraws);
    }

    [Fact]
    public void A_full_board_refusing_a_change_is_a_warning_notice()
    {
        _harness.Session.Board.Reset(TestBoards.Dots(BoardLimits.MaxObjects), TestBoards.NoAssets);

        _harness.Session.Board.Add(TestBoards.Dot());

        var (message, severity) = Assert.Single(_harness.Notifier.Notices);
        Assert.NotEmpty(message);
        Assert.Equal(NoticeSeverity.Warning, severity);
    }

    [Fact]
    public void The_session_needs_its_ports_and_real_input()
    {
        Assert.Throws<ArgumentNullException>(() => new EditorSession(null!));
        Assert.Throws<ArgumentNullException>(() => _harness.Session.SetTool(null!));
        Assert.Throws<ArgumentNullException>(() => _harness.Session.PointerPressed(null!));
        Assert.Throws<ArgumentNullException>(() => _harness.Session.PointerMoved(null!));
        Assert.Throws<ArgumentNullException>(() => _harness.Session.PointerReleased(null!));
        Assert.Throws<ArgumentNullException>(() => _harness.Session.PointerCanceled(null!));
        Assert.Throws<ArgumentNullException>(() => PanTool.Instance.Press(null!, Press.Mouse(0, 0)));
        Assert.Throws<ArgumentNullException>(() => PanTool.Instance.Press(_harness.Session, null!));
    }
}
