namespace LocalWhiteboard.Launcher;

/// <summary>
/// Where one build of the app is unpacked: its own folder, named after its payload id, under
/// <c>%LOCALAPPDATA%\LocalWhiteboard\app</c>. It is unpacked into a partial folder beside it first, and renamed with a marker
/// file inside once complete, so a half-finished unpack is never started.
/// </summary>
internal sealed class InstallLayout
{
    private const string AppExeName = "LocalWhiteboard.exe";
    private const string CompleteMarkerName = ".complete";
    private const string PartialSuffix = ".partial";

    private readonly string _id;

    /// <summary>Initializes a new instance of the <see cref="InstallLayout"/> class.</summary>
    /// <param name="localAppData">The person's local application data folder.</param>
    /// <param name="id">The build's payload id.</param>
    public InstallLayout(string localAppData, string id)
    {
        _id = id;
        Root = RootIn(localAppData);
        Folder = Path.Combine(Root, id);
    }

    /// <summary>Gets the name of the app's process, to find copies that are running.</summary>
    public static string AppProcessName => Path.GetFileNameWithoutExtension(AppExeName);

    /// <summary>Gets the folder that holds every unpacked build.</summary>
    public string Root { get; }

    /// <summary>Gets this build's folder.</summary>
    public string Folder { get; }

    /// <summary>Gets the folder this build is unpacked into before it is complete.</summary>
    public string PartialFolder => Folder + PartialSuffix;

    /// <summary>Gets the file whose presence says this build's folder is complete.</summary>
    public string CompleteMarker => Path.Combine(Folder, CompleteMarkerName);

    /// <summary>Gets the partial folder's marker, written before the folder is renamed into place.</summary>
    public string PartialCompleteMarker => Path.Combine(PartialFolder, CompleteMarkerName);

    /// <summary>Gets the app inside this build's folder.</summary>
    public string AppExe => Path.Combine(Folder, AppExeName);

    /// <summary>Gets the mutex that stops two launches of this build from unpacking it at once.</summary>
    public string UnpackMutexName => @"Local\LocalWhiteboard.Unpack." + _id;

    /// <summary>The folder that holds every unpacked build, which is known before this build's id is read.</summary>
    /// <param name="localAppData">The person's local application data folder.</param>
    /// <returns>The folder.</returns>
    public static string RootIn(string localAppData) => Path.Combine(localAppData, "LocalWhiteboard", "app");

    /// <summary>Whether an exe was started from inside a folder, whatever the case.</summary>
    /// <param name="exePath">The running exe's full path, or null when it is not known.</param>
    /// <param name="folder">The folder.</param>
    /// <returns>True when the exe is known to be under the folder.</returns>
    public static bool IsInside(string? exePath, string folder) =>
        exePath is not null && exePath.StartsWith(Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether a folder under the root belongs to another build, rather than to this one or its partial unpack.</summary>
    /// <param name="folder">The folder.</param>
    /// <returns>True for another build's folder.</returns>
    public bool IsOtherVersion(string folder) => Path.GetFileName(folder).StartsWith(_id, StringComparison.Ordinal) == false;
}
