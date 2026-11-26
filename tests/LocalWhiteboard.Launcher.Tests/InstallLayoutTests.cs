namespace LocalWhiteboard.Launcher.Tests;

/// <summary>
/// Each build unpacks into its own folder, named after its payload id, under <c>%LOCALAPPDATA%\LocalWhiteboard\app</c>.
/// It unpacks into a partial folder beside it first, and a marker file says the unpack finished.
/// </summary>
public sealed class InstallLayoutTests
{
    private const string LocalAppData = @"C:\Users\Ann\AppData\Local";
    private const string OtherBuild = @"C:\Users\Ann\AppData\Local\LocalWhiteboard\app\0f1e2d3c4b5a6978\";
    private static readonly InstallLayout _layout = new(LocalAppData, "a38812161d7ed802");

    [Fact]
    public void The_builds_live_under_local_app_data()
    {
        Assert.Equal(@"C:\Users\Ann\AppData\Local\LocalWhiteboard\app", _layout.Root);
    }

    [Fact]
    public void This_build_has_its_own_folder_named_by_its_id()
    {
        Assert.Equal(@"C:\Users\Ann\AppData\Local\LocalWhiteboard\app\a38812161d7ed802", _layout.Folder);
        Assert.Equal(@"C:\Users\Ann\AppData\Local\LocalWhiteboard\app\a38812161d7ed802\LocalWhiteboard.exe", _layout.AppExe);
    }

    [Fact]
    public void It_unpacks_beside_its_folder_and_marks_the_folder_when_complete()
    {
        Assert.Equal(@"C:\Users\Ann\AppData\Local\LocalWhiteboard\app\a38812161d7ed802.partial", _layout.PartialFolder);
        Assert.Equal(@"C:\Users\Ann\AppData\Local\LocalWhiteboard\app\a38812161d7ed802.partial\.complete", _layout.PartialCompleteMarker);
        Assert.Equal(@"C:\Users\Ann\AppData\Local\LocalWhiteboard\app\a38812161d7ed802\.complete", _layout.CompleteMarker);
    }

    [Fact]
    public void Two_launches_of_one_build_share_one_unpack_mutex()
    {
        Assert.Equal(@"Local\LocalWhiteboard.Unpack.a38812161d7ed802", _layout.UnpackMutexName);
    }

    [Fact]
    public void The_running_app_is_found_by_its_exe_name()
    {
        Assert.Equal("LocalWhiteboard", InstallLayout.AppProcessName);
    }

    [Fact]
    public void Another_builds_folder_is_another_version()
    {
        Assert.True(_layout.IsOtherVersion(OtherBuild.TrimEnd('\\')));
    }

    [Theory]
    [InlineData(@"C:\Users\Ann\AppData\Local\LocalWhiteboard\app\a38812161d7ed802")]
    [InlineData(@"C:\Users\Ann\AppData\Local\LocalWhiteboard\app\a38812161d7ed802.partial")]
    public void This_builds_folder_and_its_partial_unpack_are_not_other_versions(string folder)
    {
        Assert.False(_layout.IsOtherVersion(folder));
    }

    [Theory]
    [InlineData(@"C:\Users\Ann\AppData\Local\LocalWhiteboard\app\0f1e2d3c4b5a6978\LocalWhiteboard.exe")]
    [InlineData(@"c:\users\ann\appdata\local\localwhiteboard\APP\0F1E2D3C4B5A6978\LocalWhiteboard.exe")]
    public void A_running_exe_under_a_folder_is_inside_it_whatever_the_case(string exePath)
    {
        Assert.True(InstallLayout.IsInside(exePath, OtherBuild));
    }

    [Theory]
    [InlineData(@"C:\Users\Ann\AppData\Local\LocalWhiteboard\app\0f1e2d3c4b5a6978-other\LocalWhiteboard.exe")]
    [InlineData(@"D:\release\LocalWhiteboard.exe")]
    [InlineData(null)]
    public void A_running_exe_elsewhere_or_without_a_known_path_is_not_inside_it(string? exePath)
    {
        Assert.False(InstallLayout.IsInside(exePath, OtherBuild));
    }
}
