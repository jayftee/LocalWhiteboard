# 03: Copy by Ctrl+drag

**What to build:** With the Select tool, a Ctrl+press on an object followed by a drag drags copies of the whole selection
(adding the pressed object first if it was not selected), and the originals stay where they were. The copies follow the
pointer with snap as a move has it. On release, the copies are added in front of everything, keeping their order, as
Duplicate adds them, and they become the selection. The copy-drag is one undo step. The copies stop at the workspace edge
as a move does, and a full board refuses them with the board's limit notice, as it refuses Duplicate.

Whether a drag copies is decided at the press: releasing Ctrl during the drag does not turn it into a move. A Ctrl+press
released without moving is a Ctrl+click (ticket 01). Escape during the drag cancels it and leaves the board as it was.

**Blocked by:** 01 (Ctrl+press semantics).

**Status:** done

**Reference:** `.scratch/group-and-align/spec.md`, stories 28 and 29.

- [x] Ctrl+drag on a selected object copies the selection to where it is dropped; the originals don't move.
- [x] Ctrl+drag on an unselected object adds it, then copies the whole selection.
- [x] The copies are in front, in their original order, selected, and one undo removes them all.
- [x] Snap applies to the copies as to a move.
- [x] The copies stop at the workspace edge; a full board refuses them with its notice and leaves the board as it was.
- [x] Releasing Ctrl mid-drag still copies; Escape cancels.
- [x] `docs/product-spec.md` describes copy by Ctrl+drag.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-30, closing:** a Ctrl press on an object with the Select tool starts a `CopyDragGesture` (after adding the
object if it wasn't selected). The copies, with ids fixed at the press, follow the pointer beside the originals; on
release they go through `SelectionCommands.AddAndSelect`, as Duplicate's do, so they land in front in board order, are
selected, and are refused with the board's notice on a full board. A release without a move takes the object out, as a
Ctrl+click does. How far the copies go is the move's rule, now shared as `DragShift` (snapped, stopped at the workspace
edge).

The ticket first said a copy past the edge is refused with Duplicate's warning. The owner chose to stop the copies at the
edge as a move does; story 29 and this ticket were reworded.

Escape: before, it only cleared the selection while the gesture carried on. Now a gesture says whether Escape cancels it
(`IGesture.EscapeCancels`, false by default): move, copy, resize, turn, marquee and lasso are dropped, leaving the board
as it was; ink, shapes, the eraser, panning and the ruler carry on. Ctrl+Escape does the same, though Windows may take it
for the Start menu; letting go of Ctrl first always works, since copying is decided at the press.

Tests: `CopyDragTests`, `MoveSelectionTests` (Escape during a move), `InkToolTests` (Escape keeps the stroke), and the
ticket 01 drag tests in `SelectToolTests` are now Shift-only. The quality gate passes.
