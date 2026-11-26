using System.Xml.Linq;

namespace LocalWhiteboard.Architecture.Tests;

/// <summary>What a project file declares: the facts the layer rules are about.</summary>
internal sealed record ProjectFile(
    string Name,
    string TargetFrameworks,
    bool UsesWindowsUi,
    IReadOnlyList<string> PackageReferences,
    IReadOnlyList<string> ProjectReferences)
{
    private static readonly string[] _windowsUiProperties = ["UseWinUI", "UseWPF", "UseWindowsForms"];

    public bool TargetsWindows => TargetFrameworks.Contains("-windows", StringComparison.OrdinalIgnoreCase);

    public static IReadOnlyList<ProjectFile> LoadAll(string folder) =>
        [.. Directory.EnumerateFiles(folder, "*.csproj", SearchOption.AllDirectories).Select(Load)];

    public static ProjectFile Load(string path) => Parse(Path.GetFileNameWithoutExtension(path), XDocument.Load(path));

    public static ProjectFile Parse(string name, XDocument document)
    {
        var elements = document.Descendants().ToList();
        return new ProjectFile(
            name,
            string.Join(';', ValuesOf(elements, "TargetFramework", "TargetFrameworks")),
            _windowsUiProperties.Any(property => ValuesOf(elements, property).Any(IsTrue)),
            IncludesOf(elements, "PackageReference", include => include),
            IncludesOf(elements, "ProjectReference", ProjectNameOf));
    }

    private static IEnumerable<string> ValuesOf(IEnumerable<XElement> elements, params string[] names) =>
        elements.Where(element => names.Contains(element.Name.LocalName)).Select(element => element.Value.Trim());

    private static List<string> IncludesOf(IEnumerable<XElement> elements, string itemName, Func<string, string> nameOf) =>
        [.. elements
            .Where(element => element.Name.LocalName == itemName)
            .Select(element => (string?)element.Attribute("Include"))
            .OfType<string>()
            .Select(nameOf)];

    private static string ProjectNameOf(string include) => Path.GetFileNameWithoutExtension(include.Replace('\\', '/'));

    private static bool IsTrue(string value) => string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
}
