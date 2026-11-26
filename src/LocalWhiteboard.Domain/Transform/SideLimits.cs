namespace LocalWhiteboard.Domain.Transform;

/// <summary>What a side handle of a selection box cannot do for what is selected.</summary>
[Flags]
public enum SideLimits
{
    /// <summary>Every handle can do something.</summary>
    None = 0,

    /// <summary>A handle on the left or right can do nothing.</summary>
    FixedWidth = 1,

    /// <summary>A handle on the top or bottom can do nothing, as for a text, whose height follows from its font and width.</summary>
    FixedHeight = 2,

    /// <summary>The one object selected has no width at all (a vertical line): its two ends are the only handles that mean anything.</summary>
    NoWidth = 4,

    /// <summary>The one object selected has no height at all (a horizontal line): its two ends are the only handles that mean anything.</summary>
    NoHeight = 8,
}
