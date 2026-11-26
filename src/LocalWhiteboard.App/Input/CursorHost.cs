using LocalWhiteboard.Editor.Cursor;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Controls;

namespace LocalWhiteboard.App.Input;

/// <summary>
/// The panel the canvas sits in, whose only job is to set the mouse cursor over it. The canvas control cannot be subclassed,
/// a cursor can only be set from inside a UI element, and a cursor set on a parent shows over every child that sets none.
/// </summary>
public sealed partial class CursorHost : Grid
{
    private static readonly Dictionary<CursorKind, InputSystemCursorShape> _shapes = new()
    {
        [CursorKind.Arrow] = InputSystemCursorShape.Arrow,
        [CursorKind.Cross] = InputSystemCursorShape.Cross,
        [CursorKind.IBeam] = InputSystemCursorShape.IBeam,
        [CursorKind.Hand] = InputSystemCursorShape.Hand,
        [CursorKind.Move] = InputSystemCursorShape.SizeAll,
        [CursorKind.ResizeWestEast] = InputSystemCursorShape.SizeWestEast,
        [CursorKind.ResizeNorthSouth] = InputSystemCursorShape.SizeNorthSouth,
        [CursorKind.ResizeNorthwestSoutheast] = InputSystemCursorShape.SizeNorthwestSoutheast,
        [CursorKind.ResizeNortheastSouthwest] = InputSystemCursorShape.SizeNortheastSouthwest,
    };

    private readonly Dictionary<InputSystemCursorShape, InputSystemCursor> _cursors = [];

    /// <summary>Shows the system cursor for a kind over the canvas.</summary>
    /// <param name="kind">The kind of cursor the session wants.</param>
    public void Use(CursorKind kind)
    {
        var shape = _shapes.GetValueOrDefault(kind, InputSystemCursorShape.Arrow);
        if (_cursors.TryGetValue(shape, out var cursor) == false)
        {
            _cursors[shape] = cursor = InputSystemCursor.Create(shape);
        }

        ProtectedCursor = cursor;
    }
}
