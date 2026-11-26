using LocalWhiteboard.Domain.Color;

namespace LocalWhiteboard.Domain.Tests.Color;

public sealed class RgbTests
{
    [Fact]
    public void A_six_digit_colour_gives_each_channel_its_two_digits()
    {
        Assert.Equal(new Rgb(0xe0, 0x31, 0x31), Rgb.Parse("#e03131"));
    }

    [Fact]
    public void A_three_digit_colour_doubles_each_digit()
    {
        Assert.Equal(new Rgb(0xff, 0x00, 0xaa), Rgb.Parse("#f0a"));
    }

    [Theory]
    [InlineData("#E03131")]
    [InlineData("  #e03131 ")]
    [InlineData("e03131")]
    public void Upper_case_digits_surrounding_spaces_and_a_missing_hash_are_accepted(string text)
    {
        Assert.Equal(new Rgb(0xe0, 0x31, 0x31), Rgb.Parse(text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("#")]
    [InlineData("#ff")]
    [InlineData("#ffff")]
    [InlineData("#fffff")]
    [InlineData("#fffffff")]
    [InlineData("#ffffffff")]
    public void Any_length_but_three_or_six_digits_is_rejected(string text)
    {
        Assert.Throws<FormatException>(() => Rgb.Parse(text));
    }

    [Theory]
    [InlineData("#ggg")]
    [InlineData("#12345z")]
    public void Digits_that_are_not_hexadecimal_are_rejected(string text)
    {
        Assert.Throws<FormatException>(() => Rgb.Parse(text));
    }

    [Fact]
    public void A_colour_is_written_as_lower_case_six_digit_hex()
    {
        Assert.Equal("#e0310a", new Rgb(0xE0, 0x31, 0x0A).ToString());
    }

    [Fact]
    public void A_written_colour_reads_back_as_the_same_colour()
    {
        var colour = new Rgb(0x12, 0xab, 0xff);

        Assert.Equal(colour, Rgb.Parse(colour.ToString()));
    }
}
