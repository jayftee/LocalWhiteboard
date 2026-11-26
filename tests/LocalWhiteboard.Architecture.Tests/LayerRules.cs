namespace LocalWhiteboard.Architecture.Tests;

/// <summary>
/// The layering of the solution. Each layer may reference only the layers below it, and the platform-free layers may not
/// depend on Windows, WinUI or Win2D in any way their project file can declare. A stand-alone project (the launcher) is
/// not a layer: it references none of them, and none of them references it.
/// </summary>
internal static class LayerRules
{
    private const string LoggingLibrary = "Serilog";

    private const string LoggingAbstractions = "Microsoft.Extensions.Logging";

    private static readonly string[] _bottomUpLayers =
    [
        "LocalWhiteboard.Domain", "LocalWhiteboard.Persistence", "LocalWhiteboard.Editor", "LocalWhiteboard.Rendering", "LocalWhiteboard.App",
    ];

    private static readonly string[] _standAloneProjects = ["LocalWhiteboard.Launcher"];

    private static readonly string[] _platformFreeLayers = ["LocalWhiteboard.Domain", "LocalWhiteboard.Persistence", "LocalWhiteboard.Editor"];

    private static readonly string[] _windowsPackagePrefixes =
        ["Microsoft.WindowsAppSDK", "Microsoft.Windows.", "Microsoft.Graphics.Win2D", "Microsoft.UI.", "Microsoft.WinUI"];

    private static readonly string[] _loggingLibraryUsers = ["LocalWhiteboard.App", "LocalWhiteboard.Launcher"];

    private static readonly string[] _silentLayers = ["LocalWhiteboard.Domain"];

    public static IReadOnlyList<string> Projects { get; } = [.. _bottomUpLayers.Concat(_standAloneProjects).Order(StringComparer.Ordinal)];

    public static IReadOnlyList<string> Violations(IEnumerable<ProjectFile> projects) => [.. projects.SelectMany(project => ViolationsOf(project).Concat(LoggingViolations(project)))];

    /// <summary>
    /// Only the App and the launcher write the log (ADR 0010); the layers below the App log through the abstractions, and the
    /// Domain not at all.
    /// </summary>
    private static IEnumerable<string> LoggingViolations(ProjectFile project)
    {
        var serilog = _loggingLibraryUsers.Contains(project.Name) ? [] : PackagesStartingWith(project, LoggingLibrary)
            .Select(package => $"{project.Name} references {package}, but only the App and the launcher may use the logging library.");
        var abstractions = _silentLayers.Contains(project.Name) ? PackagesStartingWith(project, LoggingAbstractions)
            .Select(package => $"{project.Name} references {package}, but the Domain does not log.") : [];
        return serilog.Concat(abstractions);
    }

    private static IEnumerable<string> PackagesStartingWith(ProjectFile project, string prefix) =>
        project.PackageReferences.Where(package => package.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

    private static IEnumerable<string> ViolationsOf(ProjectFile project)
    {
        if (_standAloneProjects.Contains(project.Name))
        {
            return project.ProjectReferences.Select(reference => $"{project.Name} stands alone but references {reference}.");
        }

        var level = Array.IndexOf(_bottomUpLayers, project.Name);
        if (level < 0)
        {
            return [$"{project.Name} is not one of the layers."];
        }

        var violations = project.ProjectReferences
            .Where(reference => PointsUpOrOutside(reference, level))
            .Select(reference => $"{project.Name} references {reference}, which is not a layer below it.")
            .ToList();
        if (_platformFreeLayers.Contains(project.Name))
        {
            violations.AddRange(PlatformViolations(project));
        }

        return violations;
    }

    private static bool PointsUpOrOutside(string reference, int level)
    {
        var referenceLevel = Array.IndexOf(_bottomUpLayers, reference);
        return referenceLevel < 0 || referenceLevel >= level;
    }

    private static List<string> PlatformViolations(ProjectFile project)
    {
        var violations = project.PackageReferences
            .Where(IsWindowsPackage)
            .Select(package => $"{project.Name} references the Windows package {package} but must be platform-free.")
            .ToList();
        if (project.TargetsWindows)
        {
            violations.Add($"{project.Name} targets Windows ({project.TargetFrameworks}) but must be platform-free.");
        }

        if (project.UsesWindowsUi)
        {
            violations.Add($"{project.Name} turns on a Windows UI framework but must be platform-free.");
        }

        return violations;
    }

    private static bool IsWindowsPackage(string package) =>
        _windowsPackagePrefixes.Any(prefix => package.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
}
