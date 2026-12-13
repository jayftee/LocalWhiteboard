using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Persistence.Tests.Support;

namespace LocalWhiteboard.Persistence.Tests;

/// <summary>A multi-line in the file: its kind, its two ends, the nodes between them, and the version it asks for.</summary>
public sealed class BoardFileMultiLineTests
{
    private static readonly Rgb _red = new(0xe0, 0x31, 0x31);

    [Theory]
    [InlineData(ShapeKind.MultiLine, "multiline")]
    [InlineData(ShapeKind.MultiArrow, "multiarrow")]
    public void It_is_saved_with_its_ends_and_the_nodes_between_and_opens_the_same(ShapeKind kind, string name)
    {
        var saved = BoardFiles.Save(MultiLine(kind, (100, 0), (100, 80.5f)));

        var back = Assert.IsType<MultiLineObject>(Assert.Single(BoardFiles.OpenObjects(saved)));

        Assert.Contains("\"kind\": \"" + name + "\"", saved, StringComparison.Ordinal);
        Assert.Contains("\"x2\": 220,", saved, StringComparison.Ordinal);
        Assert.Contains("[100, 80.5]", saved, StringComparison.Ordinal);
        Assert.Equal(kind, back.Kind);
        Assert.Equal([(0f, 0f), (100f, 0f), (100f, 80.5f), (220f, 140f)], back.Nodes);
    }

    [Fact]
    public void One_without_nodes_between_its_ends_has_no_pts()
    {
        var saved = BoardFiles.Save(MultiLine(ShapeKind.MultiLine));

        Assert.DoesNotContain("\"pts\"", saved, StringComparison.Ordinal);
        Assert.Equal(2, Assert.IsType<MultiLineObject>(Assert.Single(BoardFiles.OpenObjects(saved))).Nodes.Count);
    }

    [Fact]
    public void Only_a_board_with_a_multi_line_is_written_as_version_2()
    {
        var straight = new LineObject(ShapeKind.Line, new ShapeCorners(0, 0, 5, 5), Appearance());

        Assert.Contains("\"version\": 1,", BoardFiles.Save(straight), StringComparison.Ordinal);
        Assert.Contains("\"version\": 2,", BoardFiles.Save(straight, MultiLine(ShapeKind.MultiArrow)), StringComparison.Ordinal);
    }

    [Fact]
    public void A_version_2_board_is_understood()
    {
        var saved = BoardFiles.Save(MultiLine(ShapeKind.MultiLine));

        Assert.False(BoardFiles.Open(saved).SavedByNewerVersion);
    }

    [Theory]
    [InlineData("""[[1, 2], [3]]""")]
    [InlineData("""[[1, 2], "there"]""")]
    [InlineData("\"here\"")]
    public void One_whose_nodes_are_damaged_is_left_out_and_counted(string nodes)
    {
        var board = BoardFiles.Open(BoardFiles.HandWritten(
            """{"type":"shape","kind":"multiline","x1":0,"y1":0,"x2":5,"y2":5,"color":"#000","pts":""" + nodes + "}"));

        Assert.Empty(board.Objects);
        Assert.Equal(1, board.SkippedObjects);
    }

    private static ShapeAppearance Appearance() => new(_red, 4f, Fill: false);

    private static MultiLineObject MultiLine(ShapeKind kind, params (float X, float Y)[] betweenNodes) =>
        new(kind, new ShapeCorners(0, 0, 220, 140), betweenNodes, Appearance());
}
