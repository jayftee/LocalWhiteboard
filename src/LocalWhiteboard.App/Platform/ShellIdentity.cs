using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;

namespace LocalWhiteboard.App.Platform;

/// <summary>
/// Tells Windows who the app is, so the taskbar groups its window and pins it properly. Started through the launcher, the
/// window's relaunch command is the launcher, so a pin keeps working after an update moves the unpacked app to a new folder.
/// </summary>
internal static partial class ShellIdentity
{
    /// <summary>Groups this app's windows on the taskbar and ties a pin to it.</summary>
    private const string AppUserModelId = "jayftee.LocalWhiteboard";

    /// <summary>Set by the launcher: the full path of the exe the person actually runs.</summary>
    private const string LauncherVariable = "LOCAL_WHITEBOARD_LAUNCHER";

    private const uint RelaunchCommandId = 2;
    private const uint RelaunchIconId = 3;
    private const uint RelaunchDisplayNameId = 4;
    private const uint AppUserModelIdId = 5;
    private const ushort VtLpwstr = 31;
    private const string DisplayName = "Local Whiteboard";

    private static readonly Guid _appUserModelPropertySet = new("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");

    /// <summary>The window's shell properties, which hold its identity and relaunch command.</summary>
    [ComImport]
    [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        /// <summary>How many properties the store holds; declared only to keep the interface's layout.</summary>
        /// <param name="count">The count.</param>
        /// <returns>An HRESULT.</returns>
        [PreserveSig]
        int GetCount(out uint count);

        /// <summary>A property's key by its index; declared only to keep the interface's layout.</summary>
        /// <param name="index">The index.</param>
        /// <param name="key">The key.</param>
        /// <returns>An HRESULT.</returns>
        [PreserveSig]
        int GetAt(uint index, out PropertyKey key);

        /// <summary>A property's value; declared only to keep the interface's layout.</summary>
        /// <param name="key">The property.</param>
        /// <param name="value">The value.</param>
        /// <returns>An HRESULT.</returns>
        [PreserveSig]
        int GetValue(ref PropertyKey key, out PropVariant value);

        /// <summary>Sets a property's value.</summary>
        /// <param name="key">The property.</param>
        /// <param name="value">The value.</param>
        /// <returns>An HRESULT.</returns>
        [PreserveSig]
        int SetValue(ref PropertyKey key, ref PropVariant value);

        /// <summary>Saves the values that were set.</summary>
        /// <returns>An HRESULT.</returns>
        [PreserveSig]
        int Commit();
    }

    /// <summary>Gives the process its identity. Call once, before any window exists.</summary>
    /// <param name="log">Where an identity that could not be set is logged.</param>
    public static void ApplyToProcess(ILogger log) =>
        Cosmetic(log, "the process's AppUserModelID", () => Marshal.ThrowExceptionForHR(SetCurrentProcessExplicitAppUserModelID(AppUserModelId)));

    /// <summary>Gives a window its identity and, when started through the launcher, the command that relaunches it.</summary>
    /// <param name="window">The window's handle.</param>
    /// <param name="log">Where an identity that could not be set is logged.</param>
    public static void ApplyToWindow(IntPtr window, ILogger log) =>
        Cosmetic(log, "the window's AppUserModelID and relaunch properties", () => SetWindowProperties(window));

    /// <summary>Applies part of the identity. A failure, thrown or returned as an HRESULT, is logged and the app carries on.</summary>
    private static void Cosmetic(ILogger log, string part, Action apply)
    {
        try
        {
            apply();
        }
#pragma warning disable CA1031 // The identity is cosmetic: without it the taskbar pin behaves as for any plain app, and the app still works.
        catch (Exception failure)
#pragma warning restore CA1031
        {
            log.ShellIdentityNotSet(part, failure);
        }
    }

    private static void SetWindowProperties(IntPtr window)
    {
        var iid = typeof(IPropertyStore).GUID;
        Marshal.ThrowExceptionForHR(SHGetPropertyStoreForWindow(window, ref iid, out var store));
        if (store is null)
        {
            return;
        }

        try
        {
            SetString(store, AppUserModelIdId, AppUserModelId);
            SetRelaunchCommand(store);
            Marshal.ThrowExceptionForHR(store.Commit());
        }
        finally
        {
            _ = Marshal.ReleaseComObject(store);
        }
    }

    private static void SetRelaunchCommand(IPropertyStore store)
    {
        if (Environment.GetEnvironmentVariable(LauncherVariable) is { Length: > 0 } launcher && File.Exists(launcher))
        {
            SetString(store, RelaunchCommandId, $"\"{launcher}\"");
            SetString(store, RelaunchIconId, $"{launcher},0");
            SetString(store, RelaunchDisplayNameId, DisplayName);
        }
    }

    private static void SetString(IPropertyStore store, uint propertyId, string value)
    {
        var key = new PropertyKey(_appUserModelPropertySet, propertyId);
        var variant = new PropVariant(VtLpwstr, Marshal.StringToCoTaskMemUni(value));
        try
        {
            _ = store.SetValue(ref key, ref variant);
        }
        finally
        {
            _ = PropVariantClear(ref variant);
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int SetCurrentProcessExplicitAppUserModelID(string appId);

    [DllImport("shell32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int SHGetPropertyStoreForWindow(IntPtr window, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore? store);

    [DllImport("ole32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int PropVariantClear(ref PropVariant variant);

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private readonly struct PropertyKey(Guid formatId, uint propertyId)
    {
        public readonly Guid FormatId = formatId;
        public readonly uint PropertyId = propertyId;
    }

    /// <summary>A PROPVARIANT holding a string; the real structure is 24 bytes on 64-bit Windows.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 24)]
    private readonly struct PropVariant(ushort type, IntPtr pointer)
    {
        [FieldOffset(0)]
        public readonly ushort Type = type;

        [FieldOffset(8)]
        public readonly IntPtr Pointer = pointer;
    }
}
