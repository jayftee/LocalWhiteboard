using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;

namespace LocalWhiteboard.Domain.Tests.Objects;

/// <summary>Notes and pictures: objects whose whole frame can be rotated, moved, resized and hit.</summary>
public sealed class NoteAndPictureTests
{
    private const float QuarterRotation = MathF.PI / 2;
    private const float HalfRotation = MathF.PI;

    public static TheoryData<string> Kinds => ["note", "picture"];

    [Theory]
    [MemberData(nameof(Kinds))]
    public void An_upright_note_or_picture_has_exactly_its_own_bounds_and_no_outline(string kind)
    {
        var specimen = Make(kind);

        Near.Box(new Bounds(10, 20, 100, 50), specimen.Bounds);
        Assert.Null(specimen.Outline);
        Assert.Equal(0f, specimen.Angle);
        Near.Point((60, 45), specimen.Middle);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void A_note_or_picture_rotated_a_quarter_stands_on_its_end_and_its_bounds_follow(string kind)
    {
        var specimen = Make(kind, QuarterRotation);

        Near.Box(new Bounds(35, -5, 50, 100), specimen.Bounds);
        Assert.Equal(4, specimen.Outline!.Count);
        Near.Point((60, 45), specimen.Middle);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void An_angle_is_kept_in_range_so_a_full_rotation_is_no_rotation(string kind)
    {
        Assert.Equal(0f, Make(kind, MathF.PI * 2).Angle);
        Near.Equal(-QuarterRotation, Make(kind, QuarterRotation * 3).Angle);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void An_upright_note_or_picture_is_hit_inside_and_within_the_tolerance_outside(string kind)
    {
        var specimen = Make(kind);

        Assert.True(specimen.HitTest((60, 45), 0));
        Assert.True(specimen.HitTest((10, 20), 0));
        Assert.False(specimen.HitTest((9, 20), 0));
        Assert.True(specimen.HitTest((9, 20), 1));
        Assert.False(specimen.HitTest((60, 100), 5));
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void A_rotated_note_or_picture_is_hit_where_it_now_is_and_not_where_it_was(string kind)
    {
        var specimen = Make(kind, QuarterRotation);

        Assert.True(specimen.HitTest((60, -1), 0));
        Assert.True(specimen.HitTest((60, 94), 0));
        Assert.False(specimen.HitTest((15, 45), 0));
        Assert.False(specimen.HitTest((60, 96), 0));
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void Rotating_about_its_own_middle_changes_only_the_angle(string kind)
    {
        var specimen = Make(kind);

        var rotated = specimen.Rotated((60, 45), QuarterRotation);

        Near.Equal(QuarterRotation, rotated.Angle);
        Near.Point((60, 45), rotated.Middle);
        Assert.Equal(specimen.Id, rotated.Id);
        Assert.Equal(100f, rotated.Frame.Width);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void Rotating_about_another_point_swings_the_middle_around_it(string kind)
    {
        var rotated = Make(kind).Rotated((0, 0), HalfRotation);

        Near.Point((-60, -45), rotated.Middle);
        Near.Equal(HalfRotation, rotated.Angle);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void Four_quarter_rotations_bring_a_note_or_picture_back_to_where_it_began(string kind)
    {
        var specimen = Make(kind);
        var rotated = specimen;
        for (var step = 0; step < 4; step++)
        {
            rotated = rotated.Rotated((7, -3), QuarterRotation);
        }

        Assert.Equal(0f, rotated.Angle);
        Near.Box(specimen.Bounds, rotated.Bounds);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void An_upright_note_or_picture_follows_a_move_and_a_resize_exactly(string kind)
    {
        Near.Box(new Bounds(15, 25, 100, 50), Make(kind).Transformed(Affine.Translate(5, 5)).Bounds);
        Near.Box(new Bounds(10, 20, 200, 45), Make(kind).Transformed(Affine.Scale(10, 20, 2, 0.9f)).Bounds);
    }

    [Fact]
    public void A_note_cannot_be_made_smaller_than_40_and_a_picture_not_smaller_than_20()
    {
        var shrunk = Affine.Scale(0, 0, 0.01f, 0.01f);

        var note = Note().Transformed(shrunk);
        var picture = Picture().Transformed(shrunk);

        Assert.Equal((NoteObject.MinSize, NoteObject.MinSize), (note.Frame.Width, note.Frame.Height));
        Assert.Equal((PictureObject.MinSize, PictureObject.MinSize), (picture.Frame.Width, picture.Frame.Height));
        Assert.Equal((40f, 20f), (NoteObject.MinSize, PictureObject.MinSize));
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void A_rotated_note_or_picture_moves_by_its_middle_and_scales_evenly(string kind)
    {
        var scaled = Make(kind, QuarterRotation).Transformed(Affine.Scale(0, 0, 2, 2));

        Near.Point((120, 90), scaled.Middle);
        Near.Equal(QuarterRotation, scaled.Angle);
        Near.Box(new Bounds(70, -10, 100, 200), scaled.Bounds);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void A_duplicate_gets_the_new_id_and_a_plain_move_keeps_the_id(string kind)
    {
        var specimen = Make(kind);
        var newId = Guid.NewGuid();

        Assert.Equal(newId, specimen.Transformed(Affine.Translate(1, 1), newId).Id);
        Assert.Equal(specimen.Id, specimen.Transformed(Affine.Translate(1, 1)).Id);
    }

    [Fact]
    public void A_note_starts_plain_and_can_change_its_colour_text_style_and_font_size()
    {
        var note = Note(0.5f);
        var blue = new Rgb(0, 0, 255);
        var bold = new TextStyle(Bold: true, Align: TextAlign.Center);

        Assert.Equal(default(TextStyle), note.TextStyle);
        Assert.Equal(blue, ((NoteObject)note.WithColor(blue)).Color);
        Assert.Null(note.PrimaryColor);
        Assert.Equal(bold, ((NoteObject)note.WithTextStyle(bold)).Style);
        Assert.Equal(StrokeStyle.NoteFontSize(10), ((NoteObject)note.WithStrokeWidth(10)).FontSize);
        var edited = note.WithText("changed");
        Assert.Equal(("changed", note.Id), (edited.Text, edited.Id));
        Assert.All(new BoardObject[] { note.WithColor(blue), note.WithTextStyle(bold), note.WithStrokeWidth(10), edited }, changed => Near.Equal(0.5f, changed.Angle));
    }

    [Fact]
    public void A_note_has_padding_and_a_default_font_size_and_must_have_words()
    {
        var note = Note();

        Assert.Equal(12f, NoteObject.Padding);
        Assert.Equal(18f, note.FontSize);
        Assert.Equal("hello", note.Text);
        Assert.Throws<ArgumentNullException>(() => new NoteObject(null!, new Bounds(0, 0, 50, 50), new NoteAppearance(TestColors.Yellow)));
    }

    [Fact]
    public void A_picture_has_no_colour_text_or_fill_and_ignores_requests_for_them()
    {
        var picture = Picture();

        Assert.Equal("asset", picture.AssetId);
        Assert.Null(picture.PrimaryColor);
        Assert.Null(picture.TextStyle);
        Assert.Same(picture, picture.WithColor(new Rgb(1, 2, 3)));
        Assert.Same(picture, picture.WithFill());
        Assert.Same(picture, picture.WithoutFill());
        Assert.Same(picture, picture.WithStrokeWidth(8));
        Assert.Same(picture, picture.WithTextStyle(new TextStyle(Bold: true)));
        Assert.Throws<ArgumentNullException>(() => new PictureObject(null!, new Bounds(0, 0, 5, 5)));
    }

    private static NoteObject Note(float angle = 0f) => new("hello", new Bounds(10, 20, 100, 50), new NoteAppearance(TestColors.Yellow), null, angle);

    private static PictureObject Picture(float angle = 0f) => new("asset", new Bounds(10, 20, 100, 50), null, angle);

    private static BoardObject Make(string kind, float angle = 0f) => kind == "note" ? Note(angle) : Picture(angle);
}
