using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;

namespace LocalWhiteboard.Editor.Tests.Support;

/// <summary>Filled rectangles with no line width, so their bounds are exactly their frame and a click anywhere inside hits them.</summary>
internal static class Boxes
{
    public static ShapeObject Filled(float left, float top, float width, float height) =>
        new(ShapeKind.Rectangle, new ShapeCorners(left, top, left + width, top + height), new ShapeAppearance(TestColors.Red, 0f, Fill: true));
}
