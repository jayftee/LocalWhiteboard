namespace LocalWhiteboard.Architecture.Tests;

public sealed class SolutionArchitectureTests
{
    [Fact]
    public void EveryLayerAndStandAloneProjectOfTheSolutionExists()
    {
        var names = ProjectFile.LoadAll(RepositoryRoot.SourceFolder()).Select(project => project.Name);

        Assert.Equal(LayerRules.Projects, names.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void TheSolutionFollowsTheLayerRules()
    {
        var projects = ProjectFile.LoadAll(RepositoryRoot.SourceFolder());

        Assert.Empty(LayerRules.Violations(projects));
    }
}
