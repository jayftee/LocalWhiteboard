using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Domain.Transform;

namespace LocalWhiteboard.Domain.Tests.Transform;

/// <summary>Which text or note a click or double-click edits: the one under the point, if it is the top-most object there.</summary>
public sealed class EditTargetTests
{
    [Fact]
    public void A_point_on_a_text_picks_that_text_and_on_a_note_picks_that_note()
    {
        var text = Text();
        var note = Note();
        BoardObject[] objects = [text, note];

        Assert.Same(text, EditTarget.At(objects, (150, 110), 4));
        Assert.Same(note, EditTarget.At(objects, (450, 130), 4));
    }

    [Fact]
    public void A_point_on_empty_board_picks_nothing()
    {
        Assert.Null(EditTarget.At([Text(), Note()], (700, 500), 4));
        Assert.Null(EditTarget.At([], (10, 10), 4));
    }

    [Fact]
    public void A_point_just_outside_a_text_still_picks_it_within_the_tolerance_and_not_beyond()
    {
        BoardObject[] objects = [Text()];

        Assert.NotNull(EditTarget.At(objects, (253, 110), 4));
        Assert.Null(EditTarget.At(objects, (256, 110), 4));
    }

    [Fact]
    public void A_shape_on_top_of_a_text_is_what_is_clicked_so_nothing_is_edited()
    {
        Assert.Null(EditTarget.At([Text(), Cover()], (150, 110), 4));
    }

    [Fact]
    public void A_text_on_top_of_a_shape_is_what_is_clicked()
    {
        var text = Text();

        Assert.Same(text, EditTarget.At([Cover(), text], (150, 110), 4));
    }

    [Fact]
    public void Of_two_overlapping_texts_the_top_one_is_picked()
    {
        var below = Text(100, 100);
        var above = Text(120, 105);

        Assert.Same(above, EditTarget.At([below, above], (150, 112), 4));
        Assert.Same(below, EditTarget.At([below, above], (105, 102), 4));
    }

    [Fact]
    public void A_rotated_text_is_picked_where_it_now_is_and_not_where_it_was()
    {
        var rotated = Text(100, 100, MathF.PI / 2);

        Assert.Same(rotated, EditTarget.At([rotated], (175, 50), 4));
        Assert.Null(EditTarget.At([rotated], (110, 112), 4));
    }

    [Fact]
    public void Strokes_pictures_and_lines_are_never_edit_targets()
    {
        BoardObject[] objects =
        [
            new StrokeObject(new StrokeAppearance(StrokeTool.Pen, TestColors.Red, 6, PressureSensitive: false), [new PenPoint(0, 0, .5f), new PenPoint(100, 0, .5f)]),
            new PictureObject("a", new Bounds(200, 0, 50, 50)),
            new ShapeObject(ShapeKind.Line, new ShapeCorners(300, 0, 400, 0), new ShapeAppearance(TestColors.Red, 4, Fill: false)),
        ];

        Assert.Null(EditTarget.At(objects, (50, 0), 4));
        Assert.Null(EditTarget.At(objects, (220, 20), 4));
        Assert.Null(EditTarget.At(objects, (350, 0), 4));
    }

    private static TextObject Text(float across = 100, float down = 100, float angle = 0f) =>
        new(new TextBlock("some text here", across, down), new TextAppearance(TestColors.Red, 20), FakeTextMeasurer.Instance, null, angle);

    private static NoteObject Note() => new("a note", new Bounds(400, 100, 100, 60), new NoteAppearance(TestColors.Yellow));

    private static ShapeObject Cover() => new(ShapeKind.Rectangle, new ShapeCorners(90, 90, 300, 140), new ShapeAppearance(TestColors.Red, 2, Fill: true));
}
