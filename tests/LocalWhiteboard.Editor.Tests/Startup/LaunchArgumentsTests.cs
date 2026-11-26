using LocalWhiteboard.Editor.Startup;

namespace LocalWhiteboard.Editor.Tests.Startup;

/// <summary>
/// A launch opens the first argument that is a board file and exists (a double-click, a drop onto the exe, "Open with"), as a
/// full path. Anything else restores the autosave.
/// </summary>
public sealed class LaunchArgumentsTests
{
    private static readonly string _folder = Path.Combine(Path.GetTempPath(), "boards");

    [Fact]
    public void No_arguments_open_nothing()
    {
        Assert.Null(LaunchArguments.BoardToOpen([], _ => true));
    }

    [Fact]
    public void An_existing_board_file_is_opened_by_its_full_path()
    {
        var board = Path.Combine(_folder, "plan.localwhiteboard");

        Assert.Equal(board, LaunchArguments.BoardToOpen([board], _ => true));
    }

    [Fact]
    public void A_relative_board_file_is_made_full_against_the_current_folder()
    {
        Assert.Equal(Path.GetFullPath("plan.localwhiteboard"), LaunchArguments.BoardToOpen(["plan.localwhiteboard"], _ => true));
    }

    [Fact]
    public void The_extension_is_matched_whatever_its_case()
    {
        var board = Path.Combine(_folder, "PLAN.LocalWhiteboard");

        Assert.Equal(board, LaunchArguments.BoardToOpen([board], _ => true));
    }

    [Fact]
    public void Files_of_other_kinds_and_missing_boards_are_passed_over_for_the_first_board_that_exists()
    {
        var picture = Path.Combine(_folder, "photo.png");
        var missing = Path.Combine(_folder, "gone.localwhiteboard");
        var first = Path.Combine(_folder, "first.localwhiteboard");
        var second = Path.Combine(_folder, "second.localwhiteboard");

        var board = LaunchArguments.BoardToOpen(["--flag", picture, missing, first, second], path => path != missing);

        Assert.Equal(first, board);
    }

    [Fact]
    public void A_board_file_that_does_not_exist_opens_nothing()
    {
        Assert.Null(LaunchArguments.BoardToOpen([Path.Combine(_folder, "gone.localwhiteboard")], _ => false));
    }
}
