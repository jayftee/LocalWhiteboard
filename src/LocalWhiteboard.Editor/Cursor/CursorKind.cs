namespace LocalWhiteboard.Editor.Cursor;

/// <summary>Which mouse cursor to show. The App maps each to the matching system cursor.</summary>
public enum CursorKind
{
    /// <summary>The ordinary arrow.</summary>
    Arrow,

    /// <summary>A cross, for drawing and placing.</summary>
    Cross,

    /// <summary>A text cursor.</summary>
    IBeam,

    /// <summary>A hand, for panning and rotating.</summary>
    Hand,

    /// <summary>Four arrows, for moving.</summary>
    Move,

    /// <summary>A left-right resize arrow.</summary>
    ResizeWestEast,

    /// <summary>An up-down resize arrow.</summary>
    ResizeNorthSouth,

    /// <summary>A resize arrow running down to the right.</summary>
    ResizeNorthwestSoutheast,

    /// <summary>A resize arrow running up to the right.</summary>
    ResizeNortheastSouthwest,
}
