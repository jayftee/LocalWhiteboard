using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Domain.Transform;
using LocalWhiteboard.Editor.Tests.Support;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>Align and Distribute leave attached lines to follow their objects, and do not count them as items.</summary>
public sealed class AttachedLineArrangeTests : IDisposable
{
    private readonly SessionHarness _harness = new();
    private readonly ShapeObject _first = Boxes.Filled(100, 100, 100, 60);
    private readonly ShapeObject _second = Boxes.Filled(300, 200, 40, 20);
    private readonly ShapeObject _third = Boxes.Filled(500, 300, 20, 20);

    public void Dispose() => _harness.Dispose();

    [Theory]
    [InlineData(AlignEdge.Left)]
    [InlineData(AlignEdge.Center)]
    [InlineData(AlignEdge.Right)]
    [InlineData(AlignEdge.Top)]
    [InlineData(AlignEdge.Middle)]
    [InlineData(AlignEdge.Bottom)]
    public void Align_puts_the_objects_in_the_same_places_with_attached_lines_selected_as_without(AlignEdge edge)
    {
        var link = Link(_second, _third);
        OnBoard(_first, _second, _third, link);
        Select(_first, _second, _third);
        _harness.Session.Commands.Align(edge);
        var expected = Places();
        _harness.Session.Board.Undo();

        Select(link, _first, _second, _third);
        _harness.Session.Commands.Align(edge);

        Assert.Equal(expected, Places());
        AssertJoined(_second, _third);
    }

    [Fact]
    public void Align_with_one_object_and_its_line_selected_lines_it_up_with_everything_else()
    {
        var link = Link(_second, _third);
        OnBoard(_first, _second, _third, link);
        Select(_second, link);

        _harness.Session.Commands.Align(AlignEdge.Left);

        Assert.Equal([new Bounds(100, 100, 100, 60), new Bounds(100, 200, 40, 20), new Bounds(500, 300, 20, 20)], Places());
        AssertJoined(_second, _third);
    }

    [Fact]
    public void One_object_lines_up_with_everything_else_but_its_own_lines_which_go_with_it()
    {
        var link = Link(_second, _first);
        OnBoard(_first, _second, link);
        Select(_second);

        _harness.Session.Commands.Align(AlignEdge.Right);

        Assert.Equal([new Bounds(100, 100, 100, 60), new Bounds(160, 200, 40, 20)], Places());
        AssertJoined(_second, _first);
    }

    [Fact]
    public void An_attached_line_alone_leaves_nothing_to_align()
    {
        var link = Link(_first, _second);
        OnBoard(_first, _second, link);
        Select(link);

        _harness.Session.Commands.Align(AlignEdge.Left);

        Assert.False(_harness.Session.PanelState.CanAlign);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void An_attached_line_picked_first_is_not_outlined_as_the_reference()
    {
        var link = Link(_second, _third);
        OnBoard(_first, _second, _third, link);

        Select(link, _first, _second);

        Assert.Equal(_first.Id, _harness.Session.Scene.Reference?.Id);
    }

    [Theory]
    [InlineData(DistributeDirection.Horizontal)]
    [InlineData(DistributeDirection.Vertical)]
    public void Distribute_puts_the_objects_in_the_same_places_with_attached_lines_selected_as_without(DistributeDirection direction)
    {
        var link = Link(_first, _third);
        OnBoard(_first, _second, _third, link);
        Select(_first, _second, _third);
        _harness.Session.Commands.Distribute(direction);
        var expected = Places();
        _harness.Session.Board.Undo();

        Select(link, _first, _second, _third);
        _harness.Session.Commands.Distribute(direction);

        Assert.Equal(expected, Places());
        AssertJoined(_first, _third);
    }

    [Fact]
    public void Two_objects_and_an_attached_line_are_too_few_to_distribute()
    {
        var link = Link(_first, _second);
        OnBoard(_first, _second, link);
        Select(_first, _second, link);

        _harness.Session.Commands.Distribute(DistributeDirection.Horizontal);

        Assert.False(_harness.Session.PanelState.CanDistribute);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    private static LineObject Link(BoardObject from, BoardObject to)
    {
        var start = from.Anchors.Single(anchor => anchor.Side == AnchorSide.Right).Position;
        var end = to.Anchors.Single(anchor => anchor.Side == AnchorSide.Left).Position;
        return new LineObject(ShapeKind.Line, new ShapeCorners(start.X, start.Y, end.X, end.Y), new ShapeAppearance(TestColors.Red, 4f, Fill: false))
        {
            Attachments = new EndAttachments(new Attachment(from.Id, AnchorSide.Right), new Attachment(to.Id, AnchorSide.Left)),
        };
    }

    private void OnBoard(params BoardObject[] boardObjects) => _harness.SelectOnNewBoard(boardObjects);

    private void Select(params BoardObject[] boardObjects)
    {
        _harness.Session.Commands.ClearSelection();
        foreach (var boardObject in boardObjects)
        {
            _harness.Session.Selection.Add(boardObject.Id);
        }
    }

    private IReadOnlyList<Bounds> Places() => [.. _harness.Session.Board.Objects.OfType<ShapeObject>().Select(box => box.Bounds)];

    private void AssertJoined(BoardObject from, BoardObject to)
    {
        var line = Assert.Single(_harness.Session.Board.Objects.OfType<LineObject>());
        var moved = Link(Current(from), Current(to));
        Assert.Equal(moved.Ends(), line.Ends());
    }

    private BoardObject Current(BoardObject original) => _harness.Session.Board.Objects.Single(boardObject => boardObject.Id == original.Id);
}
