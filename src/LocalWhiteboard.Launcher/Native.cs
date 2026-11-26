using System.Runtime.InteropServices;

namespace LocalWhiteboard.Launcher;

/// <summary>The few Windows calls the launcher needs: a message box, and telling Explorer the file types changed.</summary>
internal static partial class Native
{
    private const uint InformationIcon = 0x40;
    private const uint ErrorIcon = 0x10;
    private const int AssociationsChanged = 0x08000000;

    /// <summary>Shows a message with the information icon.</summary>
    /// <param name="caption">The box's title.</param>
    /// <param name="text">The message.</param>
    public static void ShowInformation(string caption, string text) => _ = MessageBoxW(IntPtr.Zero, text, caption, InformationIcon);

    /// <summary>Shows a message with the error icon.</summary>
    /// <param name="caption">The box's title.</param>
    /// <param name="text">The message.</param>
    public static void ShowError(string caption, string text) => _ = MessageBoxW(IntPtr.Zero, text, caption, ErrorIcon);

    /// <summary>Tells Explorer that file associations changed, so file icons and double-clicks follow at once.</summary>
    public static void NotifyAssociationsChanged() => SHChangeNotify(AssociationsChanged, 0, IntPtr.Zero, IntPtr.Zero);

    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int MessageBoxW(IntPtr window, string text, string caption, uint type);

    [LibraryImport("shell32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial void SHChangeNotify(int eventId, uint flags, IntPtr item1, IntPtr item2);
}
