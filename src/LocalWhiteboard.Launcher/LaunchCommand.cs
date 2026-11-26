namespace LocalWhiteboard.Launcher;

/// <summary>What one launch of the launcher does.</summary>
internal enum LaunchCommand
{
    /// <summary>Unpacks the app if need be, registers the file type, and starts the app.</summary>
    Run,

    /// <summary>Registers the file type and says so (<c>--register</c>).</summary>
    Register,

    /// <summary>Removes the file type and says so (<c>--unregister</c>).</summary>
    Unregister,
}
