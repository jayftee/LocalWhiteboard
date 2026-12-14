using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>
/// Copies of a diagram are joined as the original is: by Duplicate, Copy or Cut and Paste, and Ctrl+drag, a copied line
/// attaches to the copy of each object it is copied with, and its other ends are free.
/// </summary>
public sealed class CopiesStayJoinedTests : IDisposable
{
    private readonly SessionHarness _harness = new();
    private readonly ShapeObject _left = Boxes.Filled(100, 100, 100, 60);
    private readonly ShapeObject _right = Boxes.Filled(400, 100, 100, 60);
    private readonly LineObject _line;
    private readonly MultiLineObject _path;

    public CopiesStayJoinedTests()
    {
        var appearance = new ShapeAppearance(TestColors.Red, 4f, Fill: false);
        _line = new LineObject(ShapeKind.Arrow, new ShapeCorners(200, 130, 400, 130), appearance)
        {
            Attachments = new(new Attachment(_left.Id, AnchorSide.Right), new Attachment(_right.Id, AnchorSide.Left)),
        };
        _path = new MultiLineObject(ShapeKind.MultiLine, new ShapeCorners(150, 160, 450, 160), [(150, 250), (450, 250)], appearance)
        {
            Attachments = new(new Attachment(_left.Id, AnchorSide.Bottom), new Attachment(_right.Id, AnchorSide.Bottom)),
        };
        _harness.Session.SetTool(SelectTool.Instance);
        _harness.Session.Board.Reset([_left, _right, _line, _path], TestBoards.NoAssets);
    }

    public static TheoryData<string> Ways => ["Duplicate", "Copy and Paste", "Cut and Paste", "Ctrl+drag"];

    private IReadOnlyList<BoardObject> OnBoard => _harness.Session.Board.Objects;

    public void Dispose() => _harness.Dispose();

    [Theory]
    [MemberData(nameof(Ways))]
    public void Copies_of_two_objects_and_their_lines_are_joined_to_each_other(string way)
    {
        Select(_left, _right, _line, _path);

        var copies = Copy(way);

        AssertJoinedAs(copies, [_line, _path], copies[0], copies[1]);
        AssertOriginalsStay(way);
    }

    [Theory]
    [MemberData(nameof(Ways))]
    public void Copies_of_a_group_of_them_are_joined_to_each_other(string way)
    {
        Select(_left, _right, _line, _path);
        _harness.Session.Commands.Group();

        var copies = Copy(way);

        AssertJoinedAs(copies, [_line, _path], copies[0], copies[1]);
        AssertOriginalsStay(way);
    }

    [Theory]
    [MemberData(nameof(Ways))]
    public void A_line_copied_with_the_object_at_one_end_has_the_other_end_free(string way)
    {
        Select(_right, _line);

        var copies = Copy(way);

        var line = Assert.IsType<LineObject>(copies[1]);
        Assert.Equal(new EndAttachments(null, new Attachment(copies[0].Id, AnchorSide.Left)), line.Attachments);
        AssertOriginalsStay(way);
    }

    [Theory]
    [MemberData(nameof(Ways))]
    public void A_line_copied_without_its_objects_has_both_ends_free(string way)
    {
        Select(_line);

        var copies = Copy(way);

        Assert.Equal(default, Assert.IsType<LineObject>(Assert.Single(copies)).Attachments);
        AssertOriginalsStay(way);
    }

    [Theory]
    [MemberData(nameof(Ways))]
    public void An_object_copied_without_its_line_gains_none(string way)
    {
        Select(_left);

        var copies = Copy(way);

        Assert.IsType<ShapeObject>(Assert.Single(copies));
        AssertOriginalsStay(way);
    }

    [Fact]
    public void Copies_are_already_joined_while_they_are_dragged_with_Ctrl()
    {
        Select(_left, _right, _line, _path);
        var (x, y) = _left.Middle;

        _harness.Session.PointerPressed(Press.Mouse(x, y) with { Modifiers = Modifiers.Control });
        _harness.Session.PointerMoved(Press.Mouse(x + 40, y + 200) with { Modifiers = Modifiers.Control });

        var shownCopies = _harness.Session.ShownObjects.Skip(4).ToList();
        AssertJoinedAs(shownCopies, [_line, _path], shownCopies[0], shownCopies[1]);
    }

    [Fact]
    public void Pasting_again_joins_each_new_set_of_copies_to_itself()
    {
        Select(_left, _right, _line, _path);
        var firstCopies = Copy("Copy and Paste");

        Paste();

        var secondCopies = OnBoard.Skip(8).ToList();
        AssertJoinedAs(secondCopies, [_line, _path], secondCopies[0], secondCopies[1]);
        AssertJoinedAs(firstCopies, [_line, _path], firstCopies[0], firstCopies[1]);
    }

    [Fact]
    public void Moving_a_copied_object_takes_the_copied_lines_and_leaves_the_originals()
    {
        Select(_left, _right, _line, _path);
        var copies = Copy("Duplicate");
        Select(copies[0]);

        _harness.Session.Commands.Nudge(0, 10);

        Assert.Equal((224f, 164f), ((LinkObject)OnBoard[6]).PositionOf(LineEnd.Start));
        Assert.Equal((174f, 194f), ((LinkObject)OnBoard[7]).PositionOf(LineEnd.Start));
        Assert.Equal([_left, _right, _line, _path], OnBoard.Take(4));
    }

    private static void AssertJoinedAs(IReadOnlyList<BoardObject> copies, IReadOnlyList<LinkObject> originalLines, BoardObject left, BoardObject right)
    {
        var lines = copies.OfType<LinkObject>().ToList();
        Assert.Equal(originalLines.Count, lines.Count);
        foreach (var (line, original) in lines.Zip(originalLines))
        {
            Assert.Equal(new Attachment(left.Id, original.From!.Value.Side), line.From);
            Assert.Equal(new Attachment(right.Id, original.To!.Value.Side), line.To);
            foreach (var which in Enum.GetValues<LineEnd>())
            {
                var side = line.Attachments.At(which)!.Value.Side;
                var anchor = (which == LineEnd.Start ? left : right).Anchors.Single(candidate => candidate.Side == side);
                Assert.Equal(anchor.Position, line.PositionOf(which));
            }
        }
    }

    private void AssertOriginalsStay(string way)
    {
        if (way != "Cut and Paste")
        {
            Assert.Equal([_left, _right, _line, _path], OnBoard.Take(4));
        }
    }

    private void Select(params BoardObject[] boardObjects)
    {
        _harness.Session.Commands.ClearSelection();
        foreach (var boardObject in boardObjects)
        {
            _harness.Session.Selection.Add(boardObject.Id);
        }
    }

    /// <summary>Copies the selection one way and returns the copies, which are what that added to the board.</summary>
    private List<BoardObject> Copy(string way)
    {
        var beforeIds = OnBoard.Select(boardObject => boardObject.Id).ToHashSet();
        switch (way)
        {
            case "Duplicate":
                _harness.Session.Commands.Duplicate();
                break;
            case "Copy and Paste":
                _harness.Session.Clipboard.Copy();
                Paste();
                break;
            case "Cut and Paste":
                _harness.Session.Clipboard.Cut();
                Paste();
                break;
            case "Ctrl+drag":
                CtrlDrag();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(way), way, "Not a way to copy.");
        }

        return [.. OnBoard.Where(boardObject => beforeIds.Contains(boardObject.Id) is false)];
    }

    private void Paste()
    {
        _harness.Clipboard.Content = new ClipboardContent { Text = "__local_whiteboard_objects__" };
        _harness.Session.KeyDown(new KeyInput(Key.V, Modifiers.Control));
    }

    /// <summary>Drags the selection with Ctrl from a spot on the first selected object.</summary>
    private void CtrlDrag()
    {
        var pickedIds = _harness.Session.Board.Grouping.ObjectIdsIn(_harness.Session.Selection.First());
        var first = OnBoard.First(boardObject => pickedIds.Contains(boardObject.Id));
        var (x, y) = first switch
        {
            LineObject => (300f, 130f),
            _ => first.Middle,
        };
        _harness.Drag((x, y), (x + 40, y + 200), Modifiers.Control);
    }
}
