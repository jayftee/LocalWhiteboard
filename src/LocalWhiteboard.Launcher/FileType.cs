using Microsoft.Win32;
using Serilog;

namespace LocalWhiteboard.Launcher;

/// <summary>Registers and unregisters the <c>.localwhiteboard</c> file type for the current user.</summary>
internal static class FileType
{
    /// <summary>
    /// Points the file type at this exe. Entries are rewritten only when they differ, so Explorer is not refreshed on every
    /// launch. A failure (a locked-down computer) is logged as a warning: it must never stop the app from starting.
    /// </summary>
    /// <param name="log">The log, which says how many entries changed.</param>
    public static void Register(ILogger log) => Register(log, RegisterThisExe);

    /// <summary>Registers the file type with the given registration, logging what it changed, or why it failed.</summary>
    /// <param name="log">The log.</param>
    /// <param name="register">Writes the entries, and gives how many it changed.</param>
    public static void Register(ILogger log, Func<int> register)
    {
        log = log.ForContext(typeof(FileType));
        try
        {
            log.Debug("Registered the {Extension} file type: {Changed} entries changed", FileTypeEntries.Extension, register());
        }
#pragma warning disable CA1031 // Not being able to register must never stop the app from starting.
        catch (Exception failure)
#pragma warning restore CA1031
        {
            log.Warning(failure, "The {Extension} file type could not be registered", FileTypeEntries.Extension);
        }
    }

    /// <summary>Removes the file type.</summary>
    public static void Unregister()
    {
        using var classesKey = Registry.CurrentUser.CreateSubKey(FileTypeEntries.ClassesKey);
        foreach (var key in FileTypeEntries.KeysToRemove)
        {
            classesKey.DeleteSubKeyTree(key, throwOnMissingSubKey: false);
        }

        Native.NotifyAssociationsChanged();
    }

    private static int RegisterThisExe() => Environment.ProcessPath is { Length: > 0 } exe ? Write(FileTypeEntries.For(exe)) : 0;

    private static int Write(IReadOnlyList<RegistryDefault> entries)
    {
        using var classesKey = Registry.CurrentUser.CreateSubKey(FileTypeEntries.ClassesKey);
        var changedCount = entries.Count(entry => SetDefault(classesKey, entry));
        if (changedCount > 0)
        {
            Native.NotifyAssociationsChanged();
        }

        return changedCount;
    }

    private static bool SetDefault(RegistryKey classesKey, RegistryDefault entry)
    {
        using var key = classesKey.CreateSubKey(entry.SubKey);
        if (key.GetValue(null) as string == entry.Value)
        {
            return false;
        }

        key.SetValue(null, entry.Value);
        return true;
    }
}
