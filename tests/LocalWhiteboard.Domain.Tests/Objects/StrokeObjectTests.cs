using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;

namespace LocalWhiteboard.Domain.Tests.Objects;

public sealed class StrokeObjectTests
{
    private static readonly Rgb _red = TestColors.Red;
    private static readonly Rgb _blue = new(0, 0, 255);

    [Fact]
    public void The_bounds_hold_every_point_plus_half_the_line_width()
    {
        var stroke = Stroke(4, [new PenPoint(10, 20, 0.5f), new PenPoint(110, 50, 0.5f), new PenPoint(60, -5, 0.5f)]);

        Near.Box(new Bounds(8, -7, 104, 59), stroke.Bounds);
    }

    [Fact]
    public void A_stroke_with_no_points_has_empty_bounds_and_is_never_hit()
    {
        var stroke = Stroke(4, []);

        Assert.Equal(default, stroke.Bounds);
        Assert.False(stroke.HitTest((0, 0), 10));
    }

    [Theory]
    [InlineData(50, 0, 0)]
    [InlineData(50, 2, 0)]
    [InlineData(50, 3, 1)]
    [InlineData(-2, 0, 0)]
    public void A_point_within_half_the_width_plus_the_tolerance_is_on_the_stroke(float pointX, float pointY, float tolerance)
    {
        Assert.True(Line(width: 4).HitTest((pointX, pointY), tolerance));
    }

    [Theory]
    [InlineData(50, 3, 0)]
    [InlineData(-3, 0, 0)]
    [InlineData(500, 0, 0)]
    public void A_point_beyond_half_the_width_plus_the_tolerance_is_off_the_stroke(float pointX, float pointY, float tolerance)
    {
        Assert.False(Line(width: 4).HitTest((pointX, pointY), tolerance));
    }

    [Fact]
    public void A_point_inside_the_bounds_but_away_from_a_slanted_line_misses()
    {
        var diagonal = Stroke(4, [new PenPoint(0, 0, 0.5f), new PenPoint(100, 100, 0.5f)]);

        Assert.False(diagonal.HitTest((90, 10), 0));
        Assert.True(diagonal.HitTest((50, 50), 0));
    }

    [Fact]
    public void A_stroke_of_one_point_is_a_dot()
    {
        var dot = Stroke(6, [new PenPoint(10, 10, 0.5f)]);

        Assert.True(dot.HitTest((12, 10), 0));
        Assert.False(dot.HitTest((14, 10), 0));
    }

    [Fact]
    public void A_bend_in_the_stroke_is_hit_on_either_leg()
    {
        var bent = Stroke(4, [new PenPoint(0, 0, 0.5f), new PenPoint(50, 0, 0.5f), new PenPoint(50, 50, 0.5f)]);

        Assert.True(bent.HitTest((25, 0), 0));
        Assert.True(bent.HitTest((50, 25), 0));
        Assert.False(bent.HitTest((25, 25), 0));
    }

    [Fact]
    public void Moving_a_stroke_makes_a_new_one_with_the_same_id_and_leaves_the_old_one_alone()
    {
        var stroke = Line();

        var moved = Assert.IsType<StrokeObject>(stroke.Transformed(Affine.Translate(10, 20)));

        Assert.Equal(stroke.Id, moved.Id);
        Assert.Equal(new PenPoint(10, 20, 0.5f), moved.Points[0]);
        Assert.Equal(new PenPoint(110, 20, 0.5f), moved.Points[1]);
        Assert.Equal(new PenPoint(0, 0, 0.5f), stroke.Points[0]);
        Assert.NotSame(stroke.Points, moved.Points);
    }

    [Fact]
    public void Resizing_scales_the_points_about_the_opposite_shape_handle_and_keeps_the_pressure()
    {
        var stroke = new StrokeObject(new StrokeAppearance(StrokeTool.Pen, _red, 4, PressureSensitive: true), [new PenPoint(10, 10, 0.2f), new PenPoint(20, 30, 0.9f)]);

        var scaled = Assert.IsType<StrokeObject>(stroke.Transformed(Affine.Scale(10, 10, 2, 3)));

        Assert.Equal(new PenPoint(10, 10, 0.2f), scaled.Points[0]);
        Assert.Equal(new PenPoint(30, 70, 0.9f), scaled.Points[1]);
        Assert.True(scaled.PressureSensitive);
    }

    [Fact]
    public void A_duplicate_gets_the_new_id()
    {
        var newId = Guid.NewGuid();

        Assert.Equal(newId, Line().Transformed(Affine.Translate(5, 5), newId).Id);
    }

    [Fact]
    public void Rotating_a_stroke_changes_its_angle_and_swings_its_middle_without_changing_its_stored_points_shape()
    {
        var stroke = Line();

        var rotated = Assert.IsType<StrokeObject>(stroke.Rotated((0, 0), MathF.PI / 2));

        Near.Equal(MathF.PI / 2, rotated.Angle);
        Near.Point((0, 50), rotated.Middle);
        Near.Equal(100f, rotated.Frame.Width);
        Near.Equal(0f, rotated.Frame.Height);
        Assert.Equal(stroke.Id, rotated.Id);
        Assert.NotNull(rotated.Outline);
    }

    [Fact]
    public void The_world_points_of_a_rotated_stroke_are_where_it_now_appears()
    {
        var rotated = Assert.IsType<StrokeObject>(Line().Rotated((0, 0), MathF.PI / 2));

        var points = rotated.WorldPoints();

        Near.Point((0, 0), (points[0].X, points[0].Y));
        Near.Point((0, 100), (points[1].X, points[1].Y));
    }

    [Fact]
    public void The_world_points_of_an_upright_stroke_are_its_own_points()
    {
        var stroke = Line();

        Assert.Same(stroke.Points, stroke.WorldPoints());
    }

    [Fact]
    public void Rotating_a_stroke_about_its_own_middle_shares_the_points_so_nothing_has_to_be_rebuilt()
    {
        var stroke = Line();

        var rotated = Assert.IsType<StrokeObject>(stroke.Rotated(stroke.Middle, 0.7f));

        Assert.Same(stroke.Points, rotated.Points);
    }

    [Fact]
    public void Recolouring_rewidthing_and_rotating_about_its_middle_all_share_the_same_points_for_the_renderers_cache()
    {
        var stroke = Line();

        Assert.Same(stroke.Points, ((StrokeObject)stroke.WithColor(_blue)).Points);
        Assert.Same(stroke.Points, ((StrokeObject)stroke.WithStrokeWidth(9)).Points);
        Assert.Same(stroke.Points, ((StrokeObject)stroke.Rotated(stroke.Middle, 1f)).Points);
        Assert.NotSame(stroke.Points, ((StrokeObject)stroke.Transformed(Affine.Translate(1, 1))).Points);
    }

    [Fact]
    public void A_rotated_stroke_is_hit_where_it_now_is_and_not_where_it_was()
    {
        var rotated = Line().Rotated((50, 0), MathF.PI / 2);

        Assert.True(rotated.HitTest((50, 30), 0));
        Assert.True(rotated.HitTest((50, -45), 0));
        Assert.False(rotated.HitTest((10, 0), 0));
        Assert.False(rotated.HitTest((50, 60), 0));
    }

    [Fact]
    public void A_full_rotation_in_four_steps_brings_the_stroke_back()
    {
        BoardObject stroke = Line();
        for (var step = 0; step < 4; step++)
        {
            stroke = stroke.Rotated((30, 40), MathF.PI / 2);
        }

        var rotated = (StrokeObject)stroke;
        var points = rotated.WorldPoints();
        Assert.Equal(0f, rotated.Angle);
        Near.Point((0, 0), (points[0].X, points[0].Y));
        Near.Point((100, 0), (points[1].X, points[1].Y));
    }

    [Fact]
    public void Rotating_a_stroke_rotates_its_bounds_too()
    {
        var rotated = Line(width: 0).Rotated((0, 0), MathF.PI / 2);

        Near.Box(new Bounds(0, 0, 0, 100), rotated.Bounds);
    }

    [Fact]
    public void The_colour_changes_and_the_line_width_follows_the_size_slider_times_the_tools_multiplier()
    {
        var pen = Line(tool: StrokeTool.Pen);
        var highlighter = Line(tool: StrokeTool.Highlighter);

        Assert.Equal(_blue, pen.WithColor(_blue).PrimaryColor);
        Assert.Equal(4f, ((StrokeObject)pen.WithStrokeWidth(4)).Width);
        Assert.Equal(14f, ((StrokeObject)highlighter.WithStrokeWidth(4)).Width);
        Assert.Equal(pen.Id, pen.WithColor(_blue).Id);
        Assert.Equal(pen.Id, pen.WithStrokeWidth(4).Id);
        Assert.Equal(StrokeStyle.Alpha(StrokeTool.Highlighter), highlighter.Alpha);
    }

    [Fact]
    public void A_stroke_has_no_text_no_fill_and_ignores_them()
    {
        var stroke = Line();

        Assert.Null(stroke.TextStyle);
        Assert.Same(stroke, stroke.WithTextStyle(new TextStyle(Bold: true)));
        Assert.Same(stroke, stroke.WithFill());
        Assert.Same(stroke, stroke.WithoutFill());
    }

    [Fact]
    public void A_stroke_keeps_the_tool_colour_and_width_it_was_drawn_with()
    {
        var appearance = new StrokeAppearance(StrokeTool.Pencil, _blue, 3, PressureSensitive: false);

        var stroke = new StrokeObject(appearance, [new PenPoint(1, 2, 0.5f)]);

        Assert.Equal(appearance, stroke.Appearance);
        Assert.Equal((StrokeTool.Pencil, _blue, 3f), (stroke.Tool, stroke.Color, stroke.Width));
        Assert.Equal(1.5f, stroke.Reach);
    }

    private static StrokeObject Line(float width = 4, StrokeTool tool = StrokeTool.Pen) =>
        new(new StrokeAppearance(tool, _red, width, PressureSensitive: false), [new PenPoint(0, 0, 0.5f), new PenPoint(100, 0, 0.5f)]);

    private static StrokeObject Stroke(float width, PenPoint[] points) =>
        new(new StrokeAppearance(StrokeTool.Pen, _red, width, PressureSensitive: false), points);
}
