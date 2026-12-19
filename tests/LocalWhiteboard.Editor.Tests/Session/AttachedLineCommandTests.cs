using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Snapping;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Domain.Transform;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>Whatever is done to the objects of a diagram, its attached ends stay on their anchors.</summary>
public sealed class AttachedLineCommandTests : IDisposable
{
    /// <summary>The commands, each of which changes the board, by name.</summary>
    private static readonly Dictionary<string, Action<EditorSession>> _commands = new()
    {
        ["Turn left"] = session => session.Commands.RotateLeft(),
        ["Turn right"] = session => session.Commands.RotateRight(),
        ["Turn a step left"] = session => session.Commands.RotateStepLeft(),
        ["Turn a step right"] = session => session.Commands.RotateStepRight(),
        ["Ctrl+Up"] = session => session.Commands.SetAngleToZero(),
        ["Align top"] = session => session.Commands.Align(AlignEdge.Top),
        ["Distribute"] = session => session.Commands.Distribute(DistributeDirection.Horizontal),
        ["Nudge"] = session => session.Commands.Nudge(0, 10),
        ["Bring to front"] = session => session.Commands.BringToFront(),
        ["Send to back"] = session => session.Commands.SendToBack(),
        ["Bring forward"] = session => session.Commands.BringForward(),
        ["Send backward"] = session => session.Commands.SendBackward(),
        ["Width"] = session => session.PanelCommands.SetWidth(20),
        ["Colour"] = session => session.PanelCommands.SetColor(new Rgb(1, 2, 3)),
        ["Fill"] = session => session.PanelCommands.Fill(),
        ["No fill"] = session => session.PanelCommands.ClearFill(),
        ["Note colour"] = session => session.PanelCommands.SetNoteColor(new Rgb(4, 5, 6)),
        ["Italic"] = session => session.PanelCommands.ToggleItalic(),
        ["Underline"] = session => session.PanelCommands.ToggleUnderline(),
        ["Text centred"] = session => session.PanelCommands.AlignText(TextAlign.Center),
        ["Bold"] = session => session.PanelCommands.ToggleBold(),
        ["Typing"] = session =>
        {
            var words = session.Board.Objects.OfType<TextObject>().Single();
            session.Commands.ClearSelection();
            session.Selection.Add(words.Id);
            session.KeyDown(new KeyInput(Key.F2));
            session.TextEdit.Type("a much longer label");
            session.TextEdit.Commit();
        },
    };

    private readonly SessionHarness _harness = new();
    private readonly ShapeObject _box;
    private readonly TextObject _words = new(
        new TextBlock("diagram", 400, 110),
        new TextAppearance(TestColors.Red, 20),
        FakeTextMeasurer.Instance,
        angle: 0.3f);

    private readonly NoteObject _other = new(string.Empty, new Bounds(250, 400, 60, 40), new NoteAppearance(TestColors.Red, 20));

    public AttachedLineCommandTests() =>
        _box = (ShapeObject)Boxes.Filled(103, 101, 98, 62).Rotated((152, 132), 0.2f);

    public static TheoryData<string> Commands => [.. _commands.Keys];

    public static TheoryData<string> Turns => ["Turn left", "Turn right", "Turn a step left", "Turn a step right", "Ctrl+Up"];

    private EditorSession Session => _harness.Session;

    private IReadOnlyList<BoardObject> OnBoard => Session.Board.Objects;

    public void Dispose() => _harness.Dispose();

    [Theory]
    [MemberData(nameof(Commands))]
    public void A_command_keeps_attached_ends_on_their_anchors_as_one_undo_step(string command)
    {
        var before = Diagram();
        Select(_box, _words, _other);

        AssertOneStepThatStaysJoined(before, () => _commands[command](Session));
    }

    [Theory]
    [MemberData(nameof(Turns))]
    public void Turning_the_lines_with_their_objects_takes_no_end_off_its_anchor(string command)
    {
        var before = Diagram();
        Select([.. before]);

        AssertOneStepThatStaysJoined(before, () => _commands[command](Session));
    }

    [Fact]
    public void Grouping_and_ungrouping_keep_attached_ends_on_their_anchors_through_undo_and_redo()
    {
        var before = Diagram();
        Select(_box, _words);

        Session.Commands.Group();
        AssertJoined(OnBoard);
        Session.Commands.Ungroup();

        Assert.Equal(before, OnBoard);
        Session.Board.Undo();
        Assert.Equal(before, OnBoard);
        Session.Board.Redo();
        Assert.Equal(before, OnBoard);
    }

    [Theory]
    [InlineData("off")]
    [InlineData("on")]
    public void Resizing_one_object_takes_its_ends_with_it_live_and_as_one_step(string snap)
    {
        var before = Diagram();
        SetSnap(snap);
        Select(_box);

        AssertDragStaysJoined(before, SelectionBox.Of([_box])!.Value.Point(Handle.BottomRight), (60, 40));
    }

    [Theory]
    [InlineData("off")]
    [InlineData("on")]
    public void Resizing_several_objects_takes_their_ends_with_them_live_and_as_one_step(string snap)
    {
        var before = Diagram();
        SetSnap(snap);
        Select([.. before]);
        var union = Board.BoundsOf(before)!.Value;

        AssertDragStaysJoined(before, (union.Right, union.Bottom), (60, 40));
    }

    [Fact]
    public void Turning_by_the_round_handle_takes_the_ends_along_live_and_as_one_step()
    {
        var before = Diagram();
        Select([.. before]);

        AssertDragStaysJoined(before, SelectionBox.Of(before)!.Value.RotateHandle(1f), (90, 60));
    }

    [Fact]
    public void Moving_with_snap_to_grid_on_leaves_the_attached_end_on_its_anchor_off_the_grid()
    {
        var before = Diagram();
        SetSnap("on");
        Select(_box);

        AssertDragStaysJoined(before, _box.Middle, (37, 23));
    }

    [Fact]
    public void Dragging_a_node_with_snap_to_grid_on_moves_no_attached_end()
    {
        var before = Diagram();
        SetSnap("on");
        var path = before.OfType<MultiLineObject>().Single();
        Select(path);

        AssertDragStaysJoined(before, path.Nodes[1], (13, 17));
    }

    [Theory]
    [InlineData("Delete")]
    [InlineData("Cut")]
    [InlineData("Eraser")]
    public void Removing_an_object_leaves_its_lines_where_they_are_with_that_end_free(string way)
    {
        var before = Diagram();

        Remove(way, _box);

        Assert.DoesNotContain(OnBoard, boardObject => boardObject.Id == _box.Id);
        var lines = OnBoard.OfType<LinkObject>().ToList();
        Assert.Equal(2, lines.Count);
        foreach (var (line, original) in lines.Zip(before.OfType<LinkObject>()))
        {
            Assert.Equal(new EndAttachments(null, original.To), line.Attachments);
            Assert.Equal(original.PositionOf(LineEnd.Start), line.PositionOf(LineEnd.Start));
            Assert.Equal(original.PositionOf(LineEnd.End), line.PositionOf(LineEnd.End));
        }

        var after = OnBoard;
        Session.Board.Undo();
        Assert.Equal(before, OnBoard);
        Session.Board.Redo();
        Assert.Equal(after, OnBoard);
    }

    [Theory]
    [InlineData("Delete")]
    [InlineData("Cut")]
    [InlineData("Eraser")]
    public void Removing_an_object_with_its_lines_removes_them_all_in_one_step(string way)
    {
        var before = Diagram();

        Remove(way, [_box, .. before.OfType<LinkObject>()]);

        Assert.Equal([_words.Id, _other.Id], OnBoard.Select(boardObject => boardObject.Id));
        Session.Board.Undo();
        Assert.Equal(before, OnBoard);
    }

    private static (float X, float Y) Halfway((float X, float Y) from, (float X, float Y) to) => ((from.X + to.X) / 2, (from.Y + to.Y) / 2);

    private static void AssertJoined(IReadOnlyList<BoardObject> boardObjects)
    {
        var lines = boardObjects.OfType<LinkObject>().ToList();
        Assert.Equal(2, lines.Count);
        foreach (var line in lines)
        {
            foreach (var which in Enum.GetValues<LineEnd>())
            {
                var attachment = line.Attachments.At(which);
                Assert.NotNull(attachment);
                var (x, y) = AnchorOf(boardObjects, attachment.Value);
                var end = line.PositionOf(which);
                Assert.Equal(x, end.X, 0.02f);
                Assert.Equal(y, end.Y, 0.02f);
            }
        }
    }

    private static (float X, float Y) AnchorOf(IReadOnlyList<BoardObject> boardObjects, Attachment attachment) =>
        boardObjects.Single(boardObject => boardObject.Id == attachment.ObjectId).Anchors.Single(anchor => anchor.Side == attachment.Side).Position;

    /// <summary>A straight line and a path with two nodes, each from the turned box to the turned text, and a box off to the side.</summary>
    private IReadOnlyList<BoardObject> Diagram()
    {
        BoardObject[] ends = [_box, _words];
        var appearance = new ShapeAppearance(TestColors.Red, 4f, Fill: false);
        var straight = new EndAttachments(new Attachment(_box.Id, AnchorSide.Right), new Attachment(_words.Id, AnchorSide.Left));
        var (fromX, fromY) = AnchorOf(ends, straight.From!.Value);
        var (toX, toY) = AnchorOf(ends, straight.To!.Value);
        var line = new LineObject(ShapeKind.Arrow, new ShapeCorners(fromX, fromY, toX, toY), appearance) { Attachments = straight };

        var under = new EndAttachments(new Attachment(_box.Id, AnchorSide.Bottom), new Attachment(_words.Id, AnchorSide.Bottom));
        (fromX, fromY) = AnchorOf(ends, under.From!.Value);
        (toX, toY) = AnchorOf(ends, under.To!.Value);
        var path = new MultiLineObject(ShapeKind.MultiLine, new ShapeCorners(fromX, fromY, toX, toY), [(150, 250), (450, 250)], appearance)
        {
            Attachments = under,
        };

        Session.SetTool(SelectTool.Instance);
        Session.Board.Reset([_box, line, _words, path, _other], TestBoards.NoAssets);
        return OnBoard;
    }

    private void Select(params BoardObject[] boardObjects)
    {
        Session.Commands.ClearSelection();
        foreach (var boardObject in boardObjects)
        {
            Session.Selection.Add(boardObject.Id);
        }
    }

    private void SetSnap(string snap)
    {
        if (snap == "on")
        {
            Session.ToggleSnap();
        }
    }

    private void Remove(string way, params BoardObject[] boardObjects)
    {
        if (way == "Eraser")
        {
            Session.SetTool(EraserTool.Instance);
            EraseThrough(boardObjects);
            return;
        }

        Select(boardObjects);
        if (way == "Cut")
        {
            Session.Clipboard.Cut();
        }
        else
        {
            Session.Commands.Delete();
        }
    }

    /// <summary>One drag of the eraser from the middle of the first object through the middle of each of the others' first segments.</summary>
    private void EraseThrough(BoardObject[] boardObjects)
    {
        var places = boardObjects.Select(boardObject => boardObject switch
        {
            LineObject line => Halfway(line.PositionOf(LineEnd.Start), line.PositionOf(LineEnd.End)),
            MultiLineObject path => Halfway(path.Nodes[0], path.Nodes[1]),
            _ => boardObject.Middle,
        }).ToList();
        Session.PointerPressed(Press.Mouse(places[0].X, places[0].Y));
        foreach (var (x, y) in places.Skip(1))
        {
            Session.PointerMoved(Press.Mouse(x, y));
        }

        Session.PointerReleased(Press.Mouse(places[^1].X, places[^1].Y));
    }

    private void AssertOneStepThatStaysJoined(IReadOnlyList<BoardObject> before, Action change)
    {
        change();

        var after = OnBoard;
        Assert.NotEqual(before, after);
        AssertJoined(after);
        Session.Board.Undo();
        Assert.Equal(before, OnBoard);
        Assert.False(Session.Board.CanUndo);
        Session.Board.Redo();
        Assert.Equal(after, OnBoard);
    }

    /// <summary>Drags from a point, checking the diagram while the pointer is still down and again once it is let go.</summary>
    private void AssertDragStaysJoined(IReadOnlyList<BoardObject> before, (float X, float Y) from, (float X, float Y) by) =>
        AssertOneStepThatStaysJoined(before, () =>
        {
            Session.PointerPressed(Press.Mouse(from.X, from.Y));
            Session.PointerMoved(Press.Mouse(from.X + by.X, from.Y + by.Y));
            Assert.NotEqual(before, Session.ShownObjects);
            AssertJoined(Session.ShownObjects);
            Session.PointerReleased(Press.Mouse(from.X + by.X, from.Y + by.Y));
        });
}
