using LocalWhiteboard.Editor.Ports;

namespace LocalWhiteboard.Editor.Tests.Ports;

/// <summary>An error notice is shown as a dialog: what failed is its title, and why is its message.</summary>
public sealed class ErrorNoticeTests
{
    [Fact]
    public void What_failed_is_the_title_and_why_is_the_detail()
    {
        Assert.Equal(new ErrorNotice("Could not save the board", "The disk is full."), ErrorNotice.From("Could not save the board: The disk is full."));
    }

    [Fact]
    public void Only_the_first_colon_splits_it_so_the_reason_may_have_colons_of_its_own()
    {
        var notice = ErrorNotice.From(@"Could not open that file: Access denied: E:\boards\a.localwhiteboard");

        Assert.Equal(new ErrorNotice("Could not open that file", @"Access denied: E:\boards\a.localwhiteboard"), notice);
    }

    [Fact]
    public void A_notice_with_no_reason_is_all_title()
    {
        Assert.Equal(new ErrorNotice("Something failed", string.Empty), ErrorNotice.From("Something failed"));
    }
}
