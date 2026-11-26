namespace LocalWhiteboard.Launcher.Tests;

/// <summary>
/// The build stamps the payload with an id, the first 16 hex digits of the zip's SHA-256, and the launcher names the build's
/// folder after it. The stamped text is read without the space around it.
/// </summary>
public sealed class PayloadIdTests
{
    [Theory]
    [InlineData("a38812161d7ed802")]
    [InlineData("  a38812161d7ed802\r\n")]
    public void The_stamped_id_is_read_without_surrounding_space(string stamped)
    {
        Assert.Equal("a38812161d7ed802", PayloadId.Parse(stamped));
    }
}
