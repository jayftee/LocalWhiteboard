using Microsoft.UI.Xaml;

namespace LocalWhiteboard.App.Panels;

/// <summary>Turns what the panel state says shows into a visibility.</summary>
internal static class Shown
{
    /// <summary>Gets the visibility for whether something shows: visible when it does, collapsed otherwise.</summary>
    public static IReadOnlyDictionary<bool, Visibility> Visibilities { get; } = new Dictionary<bool, Visibility>
    {
        [true] = Visibility.Visible,
        [false] = Visibility.Collapsed,
    };
}
