namespace LocalWhiteboard.Launcher;

/// <summary>Reads what a launch was asked to do from its command line.</summary>
internal static class LaunchCommandParser
{
    private const string RegisterSwitch = "--register";
    private const string UnregisterSwitch = "--unregister";

    /// <summary>The command: unregistering wins over registering, and anything else starts the app.</summary>
    /// <param name="arguments">The launcher's command-line arguments.</param>
    /// <returns>The command.</returns>
    public static LaunchCommand From(IReadOnlyCollection<string> arguments)
    {
        if (arguments.Contains(UnregisterSwitch, StringComparer.OrdinalIgnoreCase))
        {
            return LaunchCommand.Unregister;
        }

        return arguments.Contains(RegisterSwitch, StringComparer.OrdinalIgnoreCase) ? LaunchCommand.Register : LaunchCommand.Run;
    }
}
