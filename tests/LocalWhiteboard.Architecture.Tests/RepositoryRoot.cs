namespace LocalWhiteboard.Architecture.Tests;

/// <summary>Finds the repository the tests were built from, by walking up to the solution file.</summary>
internal static class RepositoryRoot
{
    private const string SolutionFileName = "LocalWhiteboard.slnx";

    public static string SourceFolder() => Path.Combine(Find(), "src");

    private static string Find()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, SolutionFileName)))
            {
                return folder.FullName;
            }
        }

        throw new InvalidOperationException($"No {SolutionFileName} above {AppContext.BaseDirectory}.");
    }
}
