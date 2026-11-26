using System.Xml.Linq;

namespace LocalWhiteboard.Architecture.Tests;

public sealed class LayerRulesTests
{
    [Theory]
    [InlineData("LocalWhiteboard.Domain")]
    [InlineData("LocalWhiteboard.Persistence")]
    [InlineData("LocalWhiteboard.Editor")]
    public void PlatformFreeLayerTargetingWindowsIsAViolation(string layer)
    {
        var project = Project(layer, "<PropertyGroup><TargetFramework>net10.0-windows10.0.19041.0</TargetFramework></PropertyGroup>");

        Assert.Single(LayerRules.Violations([project]));
    }

    [Theory]
    [InlineData("UseWinUI")]
    [InlineData("UseWPF")]
    [InlineData("UseWindowsForms")]
    public void PlatformFreeLayerTurningOnAWindowsUiFrameworkIsAViolation(string property)
    {
        var project = Project("LocalWhiteboard.Domain", $"<PropertyGroup><{property}>true</{property}></PropertyGroup>");

        Assert.Single(LayerRules.Violations([project]));
    }

    [Theory]
    [InlineData("Microsoft.WindowsAppSDK")]
    [InlineData("Microsoft.Graphics.Win2D")]
    [InlineData("Microsoft.Windows.SDK.BuildTools")]
    [InlineData("Microsoft.Windows.CsWinRT")]
    public void PlatformFreeLayerReferencingAWindowsPackageIsAViolation(string package)
    {
        var project = Project("LocalWhiteboard.Editor", $"<ItemGroup><PackageReference Include=\"{package}\" Version=\"1.0.0\" /></ItemGroup>");

        Assert.Single(LayerRules.Violations([project]));
    }

    [Fact]
    public void PlatformFreeLayerMayReferenceOrdinaryPackages()
    {
        var project = Project("LocalWhiteboard.Persistence", "<ItemGroup><PackageReference Include=\"System.IO.Hashing\" Version=\"1.0.0\" /></ItemGroup>");

        Assert.Empty(LayerRules.Violations([project]));
    }

    [Theory]
    [InlineData("LocalWhiteboard.Domain", "Serilog")]
    [InlineData("LocalWhiteboard.Persistence", "Serilog.Sinks.File")]
    [InlineData("LocalWhiteboard.Editor", "Serilog.Extensions.Logging")]
    [InlineData("LocalWhiteboard.Rendering", "Serilog")]
    public void OnlyTheAppAndTheLauncherMayReferenceSerilog(string project, string package)
    {
        Assert.Single(LayerRules.Violations([Project(project, PackageReference(package))]));
    }

    [Theory]
    [InlineData("LocalWhiteboard.App")]
    [InlineData("LocalWhiteboard.Launcher")]
    public void TheAppAndTheLauncherMayReferenceSerilog(string project)
    {
        Assert.Empty(LayerRules.Violations([Project(project, PackageReference("Serilog") + PackageReference("Serilog.Sinks.File"))]));
    }

    [Fact]
    public void RenderingMayLogThroughTheAbstractions()
    {
        Assert.Empty(LayerRules.Violations([Project("LocalWhiteboard.Rendering", PackageReference("Microsoft.Extensions.Logging.Abstractions"))]));
    }

    [Fact]
    public void TheDomainDoesNotLog()
    {
        Assert.Single(LayerRules.Violations([Project("LocalWhiteboard.Domain", PackageReference("Microsoft.Extensions.Logging.Abstractions"))]));
    }

    [Theory]
    [InlineData("LocalWhiteboard.Persistence")]
    [InlineData("LocalWhiteboard.Editor")]
    public void PersistenceAndTheEditorMayLogThroughTheAbstractions(string layer)
    {
        Assert.Empty(LayerRules.Violations([Project(layer, PackageReference("Microsoft.Extensions.Logging.Abstractions"))]));
    }

    [Fact]
    public void RenderingAndAppMayUseWindows()
    {
        const string WindowsProject =
            "<PropertyGroup><TargetFramework>net10.0-windows10.0.19041.0</TargetFramework><UseWinUI>true</UseWinUI></PropertyGroup>" +
            "<ItemGroup><PackageReference Include=\"Microsoft.Graphics.Win2D\" Version=\"1.4.0\" /></ItemGroup>";

        Assert.Empty(LayerRules.Violations([Project("LocalWhiteboard.Rendering", WindowsProject), Project("LocalWhiteboard.App", WindowsProject)]));
    }

    [Theory]
    [InlineData("LocalWhiteboard.Domain", "LocalWhiteboard.Persistence")]
    [InlineData("LocalWhiteboard.Persistence", "LocalWhiteboard.Editor")]
    [InlineData("LocalWhiteboard.Editor", "LocalWhiteboard.Rendering")]
    [InlineData("LocalWhiteboard.Rendering", "LocalWhiteboard.App")]
    [InlineData("LocalWhiteboard.Domain", "LocalWhiteboard.App")]
    [InlineData("LocalWhiteboard.Editor", "LocalWhiteboard.Editor")]
    public void ReferencingALayerThatIsNotBelowIsAViolation(string layer, string reference)
    {
        Assert.Single(LayerRules.Violations([Project(layer, ProjectReference(reference))]));
    }

    [Fact]
    public void ReferencingAProjectThatIsNotALayerIsAViolation()
    {
        Assert.Single(LayerRules.Violations([Project("LocalWhiteboard.App", ProjectReference("SomethingElse"))]));
    }

    [Theory]
    [InlineData("LocalWhiteboard.Persistence", "LocalWhiteboard.Domain")]
    [InlineData("LocalWhiteboard.Editor", "LocalWhiteboard.Persistence")]
    [InlineData("LocalWhiteboard.Rendering", "LocalWhiteboard.Domain")]
    [InlineData("LocalWhiteboard.App", "LocalWhiteboard.Rendering")]
    public void ReferencingALayerBelowIsAllowed(string layer, string reference)
    {
        Assert.Empty(LayerRules.Violations([Project(layer, ProjectReference(reference))]));
    }

    [Fact]
    public void AProjectThatIsNotALayerIsAViolation()
    {
        Assert.Single(LayerRules.Violations([Project("LocalWhiteboard.Extras", string.Empty)]));
    }

    [Fact]
    public void TheLauncherStandsAloneAndMayUseWindows()
    {
        var launcher = Project(
            "LocalWhiteboard.Launcher",
            "<PropertyGroup><TargetFramework>net10.0-windows</TargetFramework></PropertyGroup><ItemGroup><PackageReference Include=\"Microsoft.Windows.CsWin32\" Version=\"1.0.0\" /></ItemGroup>");

        Assert.Empty(LayerRules.Violations([launcher]));
    }

    [Theory]
    [InlineData("LocalWhiteboard.Domain")]
    [InlineData("LocalWhiteboard.App")]
    public void TheLauncherReferencingALayerIsAViolation(string layer)
    {
        Assert.Single(LayerRules.Violations([Project("LocalWhiteboard.Launcher", ProjectReference(layer))]));
    }

    [Theory]
    [InlineData("LocalWhiteboard.App")]
    [InlineData("LocalWhiteboard.Domain")]
    public void ALayerReferencingTheLauncherIsAViolation(string layer)
    {
        Assert.Single(LayerRules.Violations([Project(layer, ProjectReference("LocalWhiteboard.Launcher"))]));
    }

    [Fact]
    public void ProjectReferencesAreNamedByTheirProjectFileWhateverTheSeparator()
    {
        var project = Project("LocalWhiteboard.App", @"<ItemGroup><ProjectReference Include=""..\LocalWhiteboard.Domain\LocalWhiteboard.Domain.csproj"" /></ItemGroup>");

        Assert.Equal(["LocalWhiteboard.Domain"], project.ProjectReferences);
    }

    private static string PackageReference(string package) => $"<ItemGroup><PackageReference Include=\"{package}\" Version=\"1.0.0\" /></ItemGroup>";

    private static string ProjectReference(string name) => $"<ItemGroup><ProjectReference Include=\"../{name}/{name}.csproj\" /></ItemGroup>";

    private static ProjectFile Project(string name, string body) =>
        ProjectFile.Parse(name, XDocument.Parse($"<Project Sdk=\"Microsoft.NET.Sdk\">{body}</Project>"));
}
