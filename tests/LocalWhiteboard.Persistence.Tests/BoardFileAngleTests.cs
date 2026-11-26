using System.Text.RegularExpressions;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Persistence.Tests.Support;

namespace LocalWhiteboard.Persistence.Tests;

/// <summary>A rotated object is saved with its angle, in degrees, and comes back rotated exactly as it was.</summary>
public sealed class BoardFileAngleTests
{
    private const float QuarterRotation = MathF.PI / 2;

    public static TheoryData<string> Kinds => Specimens.Names;

    [Theory]
    [MemberData(nameof(Kinds))]
    public void Every_kind_comes_back_rotated_exactly_as_it_was_saved(string kind)
    {
        var rotated = Specimens.Make(kind, 0.8f);

        var back = RoundTrip(rotated);

        Assert.Equal(rotated.GetType(), back.GetType());
        Assert.Equal(rotated.Angle, back.Angle, 1e-5f);
        AssertSameOnBoard(rotated, back);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void An_object_swung_round_a_far_pivot_comes_back_where_it_was(string kind)
    {
        var rotated = Specimens.Make(kind).Rotated((-300, 450), 2.2f);

        AssertSameOnBoard(rotated, RoundTrip(rotated));
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void An_upright_object_is_saved_without_any_angle(string kind)
    {
        Assert.DoesNotContain("\"angle\"", BoardFiles.Save(Specimens.Make(kind)), StringComparison.Ordinal);
    }

    [Fact]
    public void The_angle_is_written_in_degrees_and_a_quarter_rotation_reads_as_90()
    {
        var json = BoardFiles.Save(new ShapeObject(ShapeKind.Rectangle, new ShapeCorners(0, 0, 10, 10), new ShapeAppearance(TestColors.Red, 2, false), null, QuarterRotation));

        Assert.Matches(WholeDegrees(90), json);
    }

    [Theory]
    [InlineData(15)]
    [InlineData(-45)]
    [InlineData(30)]
    [InlineData(135)]
    [InlineData(180)]
    public void Common_angles_are_written_as_whole_degrees_and_read_back_exactly(int degrees)
    {
        var radians = (float)(degrees * Math.PI / 180);
        var json = BoardFiles.Save(new NoteObject("n", new Bounds(0, 0, 100, 60), new NoteAppearance(TestColors.Red), null, radians));

        Assert.Matches(WholeDegrees(degrees), json);
        Assert.Equal(GeometryMath.NormalizeAngle(radians), BoardFiles.OpenObjects(json)[0].Angle, 1e-6f);
    }

    [Fact]
    public void Saving_a_loaded_board_again_gives_the_same_file_however_many_times()
    {
        BoardObject[] objects =
        [
            Specimens.Make("stroke", 0.123456f),
            Specimens.Make("line").Rotated((5, 6), 0.7f),
            Specimens.Make("note", -2.718f),
            Specimens.Make("picture", 1.0f),
            Specimens.Make("ellipse", 0.3333f),
            Specimens.Make("styled text", 0.5f),
        ];

        var first = BoardFiles.Save(objects);
        var second = BoardFiles.Save([.. BoardFiles.OpenObjects(first)]);
        var third = BoardFiles.Save([.. BoardFiles.OpenObjects(second)]);

        Assert.Equal(BoardFiles.WithoutIds(second), BoardFiles.WithoutIds(third));
        Assert.Equal(BoardFiles.WithoutIds(first), BoardFiles.WithoutIds(second));
    }

    [Fact]
    public void An_angle_that_is_one_hundredth_of_a_degree_keeps_its_precision()
    {
        const float Radians = 0.0123f;

        var back = RoundTrip(new PictureObject("a", new Bounds(0, 0, 50, 50), null, Radians));

        Assert.Equal(Radians, back.Angle, 2e-6f);
    }

    [Fact]
    public void A_file_written_by_hand_with_an_angle_in_degrees_opens_rotated()
    {
        const string Json = """
            {"format":"local-whiteboard","objs":[
              {"type":"shape","kind":"rect","x1":0,"y1":0,"x2":100,"y2":20,"color":"#000","width":2,"fill":true,"angle":90},
              {"type":"note","x":0,"y":0,"w":50,"h":50,"color":"#fff2a8","text":"","size":18,"angle":-90},
              {"type":"image","aid":"a","x":0,"y":0,"w":50,"h":50,"angle":180},
              {"type":"stroke","tool":"pen","color":"#000","width":2,"pressure":false,"angle":45,"pts":[[0,0,0.5],[10,0,0.5]]},
              {"type":"text","x":0,"y":0,"text":"t","size":18,"color":"#000","angle":30}
            ]}
            """;

        var objects = BoardFiles.OpenObjects(Json);

        Assert.Equal(QuarterRotation, objects[0].Angle, 1e-5f);
        Assert.Equal(-QuarterRotation, objects[1].Angle, 1e-5f);
        Assert.Equal(MathF.PI, MathF.Abs(objects[2].Angle), 1e-5f);
        Assert.Equal(MathF.PI / 4, objects[3].Angle, 1e-5f);
        Assert.Equal(MathF.PI / 6, objects[4].Angle, 1e-5f);
    }

    [Theory]
    [InlineData("\"angle\":\"ninety\"")]
    [InlineData("\"angle\":null")]
    [InlineData("\"angle\":true")]
    [InlineData("\"angle\":{}")]
    [InlineData("\"other\":0")]
    public void A_missing_or_unreadable_angle_means_not_rotated_and_the_object_still_opens(string angleProperty)
    {
        var shape = "{\"type\":\"shape\",\"kind\":\"rect\",\"x1\":0,\"y1\":0,\"x2\":5,\"y2\":5,\"color\":\"#000\",\"width\":2,\"fill\":false," + angleProperty + "}";

        var back = BoardFiles.Open(BoardFiles.HandWritten(shape));

        Assert.Equal(0, back.SkippedObjects);
        Assert.Equal(0f, Assert.Single(back.Objects).Angle);
    }

    [Theory]
    [InlineData("1e30")]
    [InlineData("-1e30")]
    [InlineData("1e300")]
    [InlineData("720")]
    [InlineData("360")]
    public void An_absurd_or_full_circle_angle_is_brought_into_range_and_never_breaks_the_object(string degrees)
    {
        var json = BoardFiles.HandWritten("{\"type\":\"image\",\"aid\":\"a\",\"x\":0,\"y\":0,\"w\":50,\"h\":50,\"angle\":" + degrees + "}");

        var picture = Assert.Single(BoardFiles.OpenObjects(json));

        Assert.True(float.IsFinite(picture.Angle));
        Assert.InRange(picture.Angle, -MathF.PI, MathF.PI);
        Assert.True(float.IsFinite(picture.Bounds.Width));
    }

    [Fact]
    public void Rotated_text_is_saved_with_its_angle_and_comes_back_rotated()
    {
        var text = new TextObject(new TextBlock("hi", 1, 2), new TextAppearance(TestColors.Red, 18), FakeTextMeasurer.Instance, null, QuarterRotation);

        var json = BoardFiles.Save(text);
        var back = Assert.IsType<TextObject>(Assert.Single(BoardFiles.OpenObjects(json)));

        Assert.Matches(WholeDegrees(90), json);
        Assert.Equal(QuarterRotation, back.Angle, 1e-5f);
    }

    [Fact]
    public void A_rotated_board_keeps_its_object_order_ids_are_new_and_nothing_is_skipped()
    {
        BoardObject[] objects = [Specimens.Make("rectangle", 0.4f), Specimens.Make("stroke", 1.1f), Specimens.Make("note", -0.9f)];

        var back = BoardFiles.Open(BoardFiles.Save(objects));

        Assert.Equal(0, back.SkippedObjects);
        Assert.Equal([typeof(ShapeObject), typeof(StrokeObject), typeof(NoteObject)], back.Objects.Select(boardObject => boardObject.GetType()));
        for (var index = 0; index < objects.Length; index++)
        {
            Assert.NotEqual(objects[index].Id, back.Objects[index].Id);
            AssertSameOnBoard(objects[index], back.Objects[index]);
        }
    }

    [Fact]
    public void A_rotated_object_is_still_hit_where_it_appears_after_a_round_trip()
    {
        var rotated = Specimens.Make("rectangle").Rotated((0, 0), 0.9f);

        var back = RoundTrip(rotated);

        foreach (var point in Specimens.SurelyOn(rotated))
        {
            Assert.True(back.HitTest(point, 0.05f));
        }

        Assert.Equal(rotated.Bounds.X, back.Bounds.X, 0.01f);
        Assert.Equal(rotated.Bounds.Right, back.Bounds.Right, 0.01f);
    }

    private static Regex WholeDegrees(int degrees) => new($"\"angle\": {degrees}[,\\r\\n]");

    private static BoardObject RoundTrip(BoardObject boardObject) => Assert.Single(BoardFiles.OpenObjects(BoardFiles.Save(boardObject)));

    private static void AssertSameOnBoard(BoardObject expected, BoardObject actual)
    {
        var wanted = Specimens.OnObject(expected);
        var got = Specimens.OnObject(actual);
        Assert.Equal(wanted.Length, got.Length);
        for (var index = 0; index < wanted.Length; index++)
        {
            Assert.Equal(wanted[index].X, got[index].X, 0.01f);
            Assert.Equal(wanted[index].Y, got[index].Y, 0.01f);
        }
    }
}
