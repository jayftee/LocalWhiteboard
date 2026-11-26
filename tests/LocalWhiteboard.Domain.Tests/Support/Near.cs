using LocalWhiteboard.Domain.Geometry;

namespace LocalWhiteboard.Domain.Tests.Support;

/// <summary>Comparisons for geometry, where the last digit of a float does not matter.</summary>
internal static class Near
{
    public const float Tolerance = 1e-3f;

    public static void Equal(float expected, float actual) => Assert.Equal(expected, actual, Tolerance);

    public static void Point((float X, float Y) expected, (float X, float Y) actual)
    {
        Assert.Equal(expected.X, actual.X, Tolerance);
        Assert.Equal(expected.Y, actual.Y, Tolerance);
    }

    public static void Box(Bounds expected, Bounds actual)
    {
        Assert.Equal(expected.X, actual.X, Tolerance);
        Assert.Equal(expected.Y, actual.Y, Tolerance);
        Assert.Equal(expected.Width, actual.Width, Tolerance);
        Assert.Equal(expected.Height, actual.Height, Tolerance);
    }
}
