using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Tests.Support;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>Turning, Ctrl+Up included, never takes an attached end off its anchor.</summary>
public sealed class AttachedLineTurnTests : IDisposable
{
    private readonly SessionHarness _harness = new();
    private readonly ShapeObject _box = Boxes.Filled(100, 100, 100, 60);
    private readonly ShapeObject _other = Boxes.Filled(400, 300, 40, 20);

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void Ctrl_Up_points_a_line_attached_at_its_start_right_from_the_anchor()
    {
        var line = Line((200, 130), (200, 230), new EndAttachments(Right(_box), null));
        _harness.SelectOnNewBoard(_box, _other, line);

        _harness.Session.Commands.SetAngleToZero();

        AssertEnds((200, 130), (300, 130));
        _harness.Session.Board.Undo();
        Assert.Equal([_box, _other, line], _harness.Session.Board.Objects);
        _harness.Session.Board.Redo();
        AssertEnds((200, 130), (300, 130));
    }

    [Fact]
    public void Ctrl_Up_points_a_line_attached_at_its_end_right_into_the_anchor()
    {
        var line = Line((200, 230), (200, 130), new EndAttachments(null, Right(_box)));
        _harness.SelectOnNewBoard(_box, _other, line);

        _harness.Session.Commands.SetAngleToZero();

        AssertEnds((100, 130), (200, 130));
    }

    [Fact]
    public void Ctrl_Up_points_a_line_right_from_where_the_anchor_is_once_its_object_stands_upright()
    {
        var turned = (ShapeObject)_box.Rotated(_box.Middle, MathF.PI / 2);
        var anchor = turned.Anchors.Single(spot => spot.Side == AnchorSide.Right).Position;
        var line = Line(anchor, (300, 300), new EndAttachments(Right(turned), null));
        _harness.SelectOnNewBoard(turned, line);

        _harness.Session.Commands.SetAngleToZero();

        var shown = Assert.Single(_harness.Session.Board.Objects.OfType<LineObject>());
        var (start, end) = shown.Ends();
        Assert.Equal((200f, 130f), start);
        Assert.Equal(130f, end.Y);
        Assert.True(end.X > start.X);
    }

    [Fact]
    public void Ctrl_Up_leaves_a_line_attached_at_both_ends_and_records_no_step()
    {
        var line = Line((200, 130), (400, 310), new EndAttachments(Right(_box), new Attachment(_other.Id, AnchorSide.Left)));
        _harness.SelectOnNewBoard(_box, _other, line);

        _harness.Session.Commands.SetAngleToZero();

        Assert.Equal([_box, _other, line], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    private static Attachment Right(BoardObject box) => new(box.Id, AnchorSide.Right);

    private static LineObject Line((float X, float Y) start, (float X, float Y) end, EndAttachments attachments) =>
        new(ShapeKind.Arrow, new ShapeCorners(start.X, start.Y, end.X, end.Y), new ShapeAppearance(TestColors.Red, 4f, Fill: false))
        {
            Attachments = attachments,
        };

    private void AssertEnds((float X, float Y) start, (float X, float Y) end)
    {
        var line = Assert.Single(_harness.Session.Board.Objects.OfType<LineObject>());
        Assert.Equal((start, end), line.Ends());
    }
}
