using LocalWhiteboard.Domain.Color;

namespace LocalWhiteboard.Editor.Properties;

/// <summary>The colours the properties panel offers as swatches.</summary>
public static class Palettes
{
    /// <summary>Gets the main palette, for lines, shapes and text.</summary>
    public static IReadOnlyList<Rgb> Main { get; } =
    [
        new(0x1b, 0x1b, 0x1b), new(0xe0, 0x31, 0x31), new(0xf0, 0x8c, 0x00), new(0xff, 0xe1, 0x4d), new(0x2f, 0x9e, 0x44),
        new(0x19, 0x71, 0xc2), new(0x70, 0x48, 0xe8), new(0xd6, 0x33, 0x6b), new(0xff, 0xff, 0xff),
    ];

    /// <summary>Gets the note palette.</summary>
    public static IReadOnlyList<Rgb> Note { get; } =
    [
        new(0xff, 0xf2, 0xa8), new(0xff, 0xd6, 0xa5), new(0xff, 0xc9, 0xde), new(0xc8, 0xf7, 0xc5), new(0xbd, 0xe0, 0xfe),
        new(0xe2, 0xd1, 0xf9),
    ];

    /// <summary>Where a colour is in a palette.</summary>
    /// <param name="palette">The palette.</param>
    /// <param name="color">The colour, or null.</param>
    /// <returns>The swatch's index, or null when the colour is null or not in the palette.</returns>
    internal static int? SwatchOf(IReadOnlyList<Rgb> palette, Rgb? color)
    {
        var index = color is { } wanted ? palette.ToList().IndexOf(wanted) : -1;
        return index < 0 ? null : index;
    }
}
