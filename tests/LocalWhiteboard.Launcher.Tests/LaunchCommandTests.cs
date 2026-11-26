namespace LocalWhiteboard.Launcher.Tests;

/// <summary>
/// The launcher starts the app, unless it is asked to register or unregister the file type. Unregistering wins
/// when both are asked, and the switches are matched whatever their case and wherever they are.
/// </summary>
public sealed class LaunchCommandTests
{
    [Fact]
    public void No_arguments_start_the_app()
    {
        Assert.Equal(LaunchCommand.Run, LaunchCommandParser.From([]));
    }

    [Fact]
    public void A_board_file_starts_the_app()
    {
        Assert.Equal(LaunchCommand.Run, LaunchCommandParser.From([@"C:\boards\plan.localwhiteboard"]));
    }

    [Theory]
    [InlineData("--register")]
    [InlineData("--REGISTER")]
    public void Register_registers_the_file_type(string argument)
    {
        Assert.Equal(LaunchCommand.Register, LaunchCommandParser.From(["plan.localwhiteboard", argument]));
    }

    [Theory]
    [InlineData("--unregister")]
    [InlineData("--UnRegister")]
    public void Unregister_removes_the_file_type(string argument)
    {
        Assert.Equal(LaunchCommand.Unregister, LaunchCommandParser.From([argument]));
    }

    [Fact]
    public void Unregister_wins_over_register()
    {
        Assert.Equal(LaunchCommand.Unregister, LaunchCommandParser.From(["--register", "--unregister"]));
    }
}
