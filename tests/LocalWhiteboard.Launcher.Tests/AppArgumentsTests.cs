namespace LocalWhiteboard.Launcher.Tests;

/// <summary>
/// The app runs from its unpacked folder, not from where the launcher was started, so a relative file name would no longer
/// find its file. Every argument that is an existing file is passed on as a full path; the rest are passed on as they are.
/// </summary>
public sealed class AppArgumentsTests
{
    [Fact]
    public void An_existing_relative_file_is_passed_on_as_a_full_path()
    {
        Assert.Equal([Path.GetFullPath("plan.localwhiteboard")], AppArguments.For(["plan.localwhiteboard"], _ => true));
    }

    [Fact]
    public void Arguments_that_are_not_files_are_passed_on_unchanged_and_in_order()
    {
        var arguments = AppArguments.For(["--flag", "plan.localwhiteboard", "missing.png"], argument => argument == "plan.localwhiteboard");

        Assert.Equal(["--flag", Path.GetFullPath("plan.localwhiteboard"), "missing.png"], arguments);
    }

    [Fact]
    public void No_arguments_pass_nothing_on()
    {
        Assert.Empty(AppArguments.For([], _ => true));
    }
}
