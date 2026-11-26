using LocalWhiteboard.Editor.Startup;

namespace LocalWhiteboard.Editor.Tests.Startup;

/// <summary>
/// One copy of the app runs per data folder, so the mutex and pipe names come from the folder. Two copies
/// started on the same folder find each other, so they never own the same autosave at once.
/// </summary>
public sealed class InstanceNamesTests
{
    private const string AnnsFolder = @"C:\Users\Ann\AppData\Local\LocalWhiteboard";

    [Fact]
    public void The_names_come_from_the_first_sixteen_hex_digits_of_the_folders_sha256()
    {
        var names = InstanceNames.For(AnnsFolder);

        Assert.Equal(@"Local\LocalWhiteboard.0B42E24BDFA924E5", names.Mutex);
        Assert.Equal("LocalWhiteboard.0B42E24BDFA924E5", names.Pipe);
    }

    [Fact]
    public void The_same_folder_in_another_case_is_the_same_copy()
    {
        Assert.Equal(InstanceNames.For(AnnsFolder), InstanceNames.For(AnnsFolder.ToUpperInvariant()));
    }

    [Fact]
    public void Another_data_folder_is_a_separate_copy()
    {
        var test = InstanceNames.For(@"E:\tests\data");

        Assert.NotEqual(InstanceNames.For(AnnsFolder).Mutex, test.Mutex);
        Assert.NotEqual(InstanceNames.For(AnnsFolder).Pipe, test.Pipe);
    }
}
