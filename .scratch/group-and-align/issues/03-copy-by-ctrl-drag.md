# 03: Copy by Ctrl+drag

**What to build:** With the Select tool, a Ctrl+press on an object followed by a drag drags copies of the whole selection
(adding the pressed object first if it was not selected), and the originals stay where they were. The copies follow the
pointer with snap as a move has it. On release, the copies are added in front of everything, keeping their order, as
Duplicate adds them, and they become the selection. The copy-drag is one undo step. It is refused like Duplicate: with
Duplicate's warning at the workspace edge, and with the board's limit notice on a full board.

Whether a drag copies is decided at the press: releasing Ctrl during the drag does not turn it into a move. A Ctrl+press
released without moving is a Ctrl+click (ticket 01). Escape during the drag cancels it and leaves the board as it was.

**Blocked by:** 01 (Ctrl+press semantics).

**Status:** ready-for-agent

**Reference:** `.scratch/group-and-align/spec.md`, stories 28 and 29.

- [ ] Ctrl+drag on a selected object copies the selection to where it is dropped; the originals don't move.
- [ ] Ctrl+drag on an unselected object adds it, then copies the whole selection.
- [ ] The copies are in front, in their original order, selected, and one undo removes them all.
- [ ] Snap applies to the copies as to a move.
- [ ] Refusals at the workspace edge and on a full board, each with its notice, leave the board as it was.
- [ ] Releasing Ctrl mid-drag still copies; Escape cancels.
- [ ] `docs/product-spec.md` describes copy by Ctrl+drag.
- [ ] Meets the spec's Definition of Done.

## Comments
