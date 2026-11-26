using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>The Fit button: everything on the board, as large as fits, or back to the start view on an empty board.</summary>
public sealed class FitToContentTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void Fit_shows_everything_on_the_board_centred()
    {
        _harness.Session.Board.Reset([Boxes.Filled(100, 100, 100, 50), Boxes.Filled(500, 300, 100, 50)], TestBoards.NoAssets);

        _harness.Session.FitToContent();

        var view = _harness.Session.Viewport.View;
        Near.Point((400, 300), _harness.Session.Viewport.ToScreen((350, 225)));
        Assert.True(view.Scale > 1f);
    }

    [Fact]
    public void Fit_on_an_empty_board_goes_back_to_no_pan_at_100_percent()
    {
        _harness.Session.Viewport.Show(new BoardView(30, 40, 3f));

        _harness.Session.FitToContent();

        Assert.Equal(BoardView.Default, _harness.Session.Viewport.View);
    }
}
