# 16: Selection commands: delete, duplicate, arrange, nudge, quarter rotations and select all

**What to build:** The commands that act on the selection. Each is one undo step, and each is reachable from both the
key map and the actions-panel buttons.

| Command | Behaviour |
|---|---|
| Delete | Delete and Backspace remove the selection. |
| Duplicate | Ctrl+D copies the selection with a 24-unit offset and selects the copies. Refused at the workspace edge or when the board is full. |
| Bring to front / Send to back | `]` and `[`. |
| Bring forward / Send backward one step | Ctrl+] and Ctrl+[. Each moves the selection past the nearest object it doesn't already pass. |
| Nudge | The arrow keys move the selection 1 unit, or 10 with Shift. A run of nudges is one undo step. A nudge is refused at the workspace edge with an informational notice. |
| Turn left / Turn right | Quarter rotations about the box centre. Refused at the workspace edge with a notice. |
| Select all | Ctrl+A switches to Select and selects everything. |
| Clear selection | Escape. |
| Undo / Redo | Ctrl+Z, Ctrl+Shift+Z and Ctrl+Y. |

**Blocked by:** 14

**Status:** done

**Reference:** `docs/product-spec.md` section 2.3; the UI driver `Run-Actions.ps1`.

- [x] Session tests cover each command through the key map, and through the command directly as a button would call it,
      including every refusal and its notice.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25, closing:** the commands are in `SelectionCommands` (Editor/Selection), reached as
`EditorSession.Commands`. The buttons call it, and `StandardKeys` binds the keys to the same methods:
`Delete`, `Duplicate`, `BringToFront`, `SendToBack`, `BringForward`, `SendBackward`, `Nudge(across, down)`, `RotateLeft`,
`RotateRight`, `SelectAll` and `ClearSelection`. Undo and redo are `EditorSession.Undo()` and `Redo()`. The rules:
- Duplicate offsets by 24. It is refused with "That would put something past the edge of the workspace." (Warning) at the
  edge. On a full board, the board's own `LimitReached` notice says so. The selection then stays as it was.
- To front and to back always commit when something is selected, even when the
  order does not change. One-step moves commit only when something moved.
- Nudges commit under the coalesce key `"nudge"`, so a run is one undo step. Undo and redo break the run. A nudge past the
  edge is refused with "That is the edge of the workspace." (Informational).
- Quarter rotations use `SelectionRotation.Rotate` about the selection box's middle. They are refused with the same edge
  notice as Duplicate (Warning).
- Select all switches to Select first.

The methods say "Rotate", as the glossary asks ("Avoid: Turn"). The buttons are labelled Turn left and Turn right, the
plainer words for the person. The ticket asks for every command to be on a key, but quarter rotations have no key: the spec lists a
quarter-rotation shortcut as out of scope. The key map's Shift fallback gives Shift+]/[, Ctrl+Shift+D/A/]/[,
Shift+Delete and Shift+Escape the same meaning as without Shift.

`SelectionCommands.AddAndSelect` is internal, ready for paste (ticket 20).

Tests:
- `DeleteCommandTests`
- `DuplicateCommandTests`
- `ArrangeCommandTests`
- `NudgeCommandTests`
- `QuarterRotationCommandTests`
- `SelectAllAndUndoTests`

The quality gate passes.
