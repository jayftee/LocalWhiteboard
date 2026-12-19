using LocalWhiteboard.Domain.Transform;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Cursor;

/// <summary>Which cursor a situation shows: a drag decides first, then the hand, then the ruler, then the tool and the selection.</summary>
public static class CursorRules
{
    private const float FortyFiveDegrees = MathF.PI / 4;

    /// <summary>The cursor for a situation.</summary>
    /// <param name="situation">The tool, the drag and what the pointer is over.</param>
    /// <returns>The cursor.</returns>
    public static CursorKind Choose(CursorSituation situation) => WhileDragging(situation) ?? WhileIdle(situation);

    /// <summary>
    /// The resize cursor for a handle on a box rotated by <paramref name="boxAngle"/>. A corner resizes along its 45 degree
    /// diagonal and a side across itself, whatever the box's shape; rotated with the box, that direction goes to the nearest of
    /// the four double-headed arrows.
    /// </summary>
    /// <param name="handle">The handle.</param>
    /// <param name="boxAngle">How far the box is rotated, clockwise on screen.</param>
    /// <returns>The resize cursor.</returns>
    public static CursorKind ForHandle(Handle handle, float boxAngle)
    {
        var (fractionX, fractionY) = HandleLayout.Fractions(handle);
        var direction = MathF.Atan2(Side(fractionY), Side(fractionX)) + boxAngle;
        var axis = direction % MathF.PI;
        if (axis < 0)
        {
            axis += MathF.PI;
        }

        return ((int)MathF.Round(axis / FortyFiveDegrees) % 4) switch
        {
            0 => CursorKind.ResizeWestEast,
            1 => CursorKind.ResizeNorthwestSoutheast,
            2 => CursorKind.ResizeNorthSouth,
            _ => CursorKind.ResizeNortheastSouthwest,
        };
    }

    private static CursorKind? WhileDragging(CursorSituation situation) => situation.Drag switch
    {
        CursorDrag.Pan or CursorDrag.Move => CursorKind.Move,
        CursorDrag.Resize => situation.Handle is { } dragged ? ForHandle(dragged.Handle, dragged.BoxAngle) : CursorKind.Arrow,
        CursorDrag.Rotate => CursorKind.Hand,
        CursorDrag.Tool => situation.Tool.Cursor,
        CursorDrag.Marquee => CursorKind.Arrow,
        _ => null,
    };

    private static CursorKind WhileIdle(CursorSituation situation)
    {
        if (situation.Tool == PanTool.Instance)
        {
            return CursorKind.Hand;
        }

        return situation.Ruler switch
        {
            RulerPart.RotateHandle => CursorKind.Hand,
            RulerPart.Body => CursorKind.Move,
            _ => situation.Tool == SelectTool.Instance ? OverSelection(situation) : situation.Tool.Cursor,
        };
    }

    private static CursorKind OverSelection(CursorSituation situation)
    {
        if (situation.Over.HasFlag(PointerOver.RotateHandle))
        {
            return CursorKind.Hand;
        }

        if (situation.Over.HasFlag(PointerOver.EndOrNodeHandle))
        {
            return CursorKind.Move;
        }

        if (situation.Handle is { } under)
        {
            return ForHandle(under.Handle, under.BoxAngle);
        }

        return situation.Over.HasFlag(PointerOver.Selection) ? CursorKind.Move : CursorKind.Arrow;
    }

    private static float Side(float fraction) => fraction switch
    {
        0.5f => 0f,
        < 0.5f => -1f,
        _ => 1f,
    };
}
