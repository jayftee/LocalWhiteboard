using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Persistence.Tests.Support;

namespace LocalWhiteboard.Persistence.Tests;

/// <summary>An attached end in the file: <c>from</c> and <c>to</c>, and the version they ask for.</summary>
public sealed class BoardFileAttachmentTests
{
    private const string BoxId = "1b7f0c52-9a3e-4d18-8c61-2f4b7a9d0e11";

    private static readonly ShapeObject _box = new(
        ShapeKind.Rectangle,
        new ShapeCorners(0, 0, 100, 60),
        new ShapeAppearance(TestColors.Red, 4f, Fill: false),
        Guid.Parse(BoxId));

    [Fact]
    public void Only_the_attached_ends_are_written_and_the_board_is_version_2()
    {
        var saved = BoardFiles.Save(_box, Line(new EndAttachments(null, new Attachment(_box.Id, AnchorSide.Bottom))));

        Assert.Contains("\"version\": 2,", saved, StringComparison.Ordinal);
        Assert.Contains("\"at\": \"bottom\"", saved, StringComparison.Ordinal);
        Assert.Contains("\"to\": {", saved, StringComparison.Ordinal);
        Assert.DoesNotContain("\"from\"", saved, StringComparison.Ordinal);
    }

    [Fact]
    public void A_line_with_both_ends_free_has_neither_key_and_stays_version_1()
    {
        var saved = BoardFiles.Save(_box, Line(default));

        Assert.Contains("\"version\": 1,", saved, StringComparison.Ordinal);
        Assert.DoesNotContain("\"from\"", saved, StringComparison.Ordinal);
        Assert.DoesNotContain("\"to\"", saved, StringComparison.Ordinal);
    }

    [Fact]
    public void An_attached_line_opens_attached_even_when_its_object_comes_later()
    {
        var attachments = new EndAttachments(new Attachment(_box.Id, AnchorSide.Top), new Attachment(_box.Id, AnchorSide.Left));
        var saved = BoardFiles.Save(Line(attachments), _box);

        var back = Assert.IsType<LineObject>(BoardFiles.OpenObjects(saved)[0]);

        Assert.Equal(attachments, back.Attachments);
    }

    [Theory]
    [InlineData("""{"id":"2c8a1d63-0b4f-4e29-9d72-3a5c8b0e1f22","at":"top"}""")]
    [InlineData("""{"id":"1b7f0c52-9a3e-4d18-8c61-2f4b7a9d0e11","at":"middle"}""")]
    [InlineData("""{"id":"1b7f0c52-9a3e-4d18-8c61-2f4b7a9d0e11"}""")]
    [InlineData("""{"at":"top"}""")]
    [InlineData("\"top\"")]
    [InlineData("""[1, {"a": 2}]""")]
    public void An_attachment_that_leads_nowhere_is_dropped_and_the_line_kept(string from)
    {
        var board = BoardFiles.Open(HandWritten(from));

        var line = Assert.IsType<LineObject>(board.Objects[1]);
        Assert.Equal(default, line.Attachments);
        Assert.Equal((5f, 6f), line.PositionOf(LineEnd.End));
        Assert.Equal(0, board.SkippedObjects);
    }

    [Fact]
    public void An_attachment_to_something_with_no_anchors_is_dropped()
    {
        var onItself = BoardFiles.Open(BoardFiles.HandWritten(
            """{"type":"shape","kind":"line","id":"1b7f0c52-9a3e-4d18-8c61-2f4b7a9d0e11","x1":0,"y1":0,"x2":5,"y2":6,"color":"#000","to":{"id":"1b7f0c52-9a3e-4d18-8c61-2f4b7a9d0e11","at":"top"}}"""));

        Assert.Equal(default, Assert.IsType<LineObject>(Assert.Single(onItself.Objects)).Attachments);
    }

    private static string HandWritten(string from) => BoardFiles.HandWritten(
        """{"type":"shape","kind":"rect","id":"1b7f0c52-9a3e-4d18-8c61-2f4b7a9d0e11","x1":0,"y1":0,"x2":100,"y2":60,"color":"#000"},"""
        + """{"type":"shape","kind":"line","x1":0,"y1":0,"x2":5,"y2":6,"color":"#000","from":""" + from + "}");

    private static LineObject Line(EndAttachments attachments) =>
        new(ShapeKind.Line, new ShapeCorners(0, 0, 50, 0), new ShapeAppearance(TestColors.Red, 4f, Fill: false)) { Attachments = attachments };
}
