using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Transform;
using LocalWhiteboard.Editor.Ruling;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Viewing;

/// <summary>Everything one frame of the canvas draws, taken from the editor at one moment. The renderer only reads it.</summary>
public sealed record Scene
{
    /// <summary>Gets the view: the pan, in screen units, and the zoom.</summary>
    public required BoardView View { get; init; }

    /// <summary>Gets the part of the board the canvas shows.</summary>
    public required Bounds VisibleArea { get; init; }

    /// <summary>Gets the background pattern and whether the board is dark.</summary>
    public required BoardLook Look { get; init; }

    /// <summary>Gets the objects to draw, bottom first: those shown that touch the view.</summary>
    public required IReadOnlyList<BoardObject> Objects { get; init; }

    /// <summary>Gets how many objects the board shows in all, in view or not, counting a text or note being edited.</summary>
    public required int ShownCount { get; init; }

    /// <summary>Gets the level of detail to draw the objects with: 1 for full detail, larger for coarser.</summary>
    public required float Detail { get; init; }

    /// <summary>Gets the selected objects, as they are shown now, each outlined.</summary>
    public required IReadOnlyList<BoardObject> SelectedObjects { get; init; }

    /// <summary>Gets the bounds of each selected group, as it is shown now, outlined around its members.</summary>
    public IReadOnlyList<Bounds> SelectedGroupBounds { get; init; } = [];

    /// <summary>Gets the bounds of the reference when it is a group, outlined more heavily as a whole: null otherwise.</summary>
    public Bounds? ReferenceGroupBounds { get; init; }

    /// <summary>Gets the reference when it is an object, as it is shown now, outlined more heavily: null unless several objects or groups are selected.</summary>
    public BoardObject? Reference { get; init; }

    /// <summary>Gets the selection box whose rotation and resize handles show, or null when none show.</summary>
    public required SelectionBox? SelectionBox { get; init; }

    /// <summary>Gets the object being made, drawn on top of the others: a stroke being drawn or a shape being dragged out.</summary>
    public BoardObject? LiveObject { get; init; }

    /// <summary>Gets the marquee being dragged out, on the board, or null.</summary>
    public Bounds? Marquee { get; init; }

    /// <summary>Gets the lasso loop being drawn, on the board, or null.</summary>
    public IReadOnlyList<(float X, float Y)>? LassoLoop { get; init; }

    /// <summary>Gets the anchors to show around the start or end being placed, or null.</summary>
    public AnchorMarks? Anchors { get; init; }

    /// <summary>Gets where the ruler lies, or null while it is off.</summary>
    public RulerPose? Ruler { get; init; }

    /// <summary>Gets where the eraser's ring is, on the screen, or null when there is none.</summary>
    public (float X, float Y)? EraserRing { get; init; }
}
