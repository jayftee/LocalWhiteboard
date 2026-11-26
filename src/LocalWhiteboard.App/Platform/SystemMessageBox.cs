using System.Runtime.InteropServices;

namespace LocalWhiteboard.App.Platform;

/// <summary>The system's own message box, which needs no window: for what goes wrong after the window has closed.</summary>
internal static class SystemMessageBox
{
    private const uint ErrorIcon = 0x10;

    /// <summary>Shows a message with the error icon, and waits until the person closes it.</summary>
    /// <param name="caption">The box's title.</param>
    /// <param name="text">The message.</param>
    public static void ShowError(string caption, string text) => _ = MessageBoxW(IntPtr.Zero, text, caption, ErrorIcon);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int MessageBoxW(IntPtr window, string text, string caption, uint type);
}
