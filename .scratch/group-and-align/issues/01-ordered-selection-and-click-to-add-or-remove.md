# 01: Ordered selection, and Shift+click or Ctrl+click to add or remove one object

**What to build:** The selection keeps the order its objects were picked in, and that order survives removals. With the
Select tool, Shift+click or Ctrl+click on an unselected object adds it to the end of the selection; on a selected object it
takes it out. The first object in the selection is the reference (glossary), even if nothing draws it yet.

A Shift+ or Ctrl+press on an unselected object adds it at once, so a drag that follows moves the whole selection with it.
A Shift+ or Ctrl+press on a selected object takes it out on release, only if the pointer did not move; if it moved, the
selection was moved and stays as it was. Handle drags keep their own Shift meaning.

A marquee, lasso and select all still replace the selection, and add what they pick in stacking order, backmost first.

**Blocked by:** None (can start immediately).

**Status:** done

**Reference:** `.scratch/group-and-align/spec.md`, stories 15, 19 and 20, and "Selection" and "Pointer" under
Implementation Decisions.

- [x] The selection's order is the order of picking, and stays so after removals followed by adds.
- [x] Shift+click and Ctrl+click add an unselected object and remove a selected one; a click without either still selects
      only what was clicked.
- [x] A Shift/Ctrl+press on an unselected object followed by a drag moves the whole selection including it.
- [x] A Shift/Ctrl+press on a selected object followed by a drag moves the selection and removes nothing.
- [x] When the reference leaves the selection (removed, deleted, undone away), the next object becomes the reference.
- [x] Marquee, lasso and select all pick backmost first.
- [x] `docs/product-spec.md` sections 2.3 and 2.14 describe adding and removing with Shift and Ctrl.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-30, closing:** the selection (`SelectionSet`) keeps the order of picking: a list for the order and a set for
lookups, so a removal followed by an add puts the new id last. `KeepOnly` keeps the order of what stays, so when the
reference leaves the board the next object becomes the reference. Marquee, lasso and select all already add in stacking
order, backmost first; tests now pin that down.

In the Select tool, Ctrl now does what Shift does. Shift+click was already adding and removing, but it took a selected
object out at the press and started no move. Now a Shift/Ctrl press on a selected object starts a move, and the move
gesture takes the object out on release only if nothing moved.

Left as it was:
- Any move, however small, counts as a move. The editor has no click tolerance for any drag, so a plain click with a
  tiny jitter also nudges. A tolerance would be its own change.
- Escape during a drag clears the selection but doesn't cancel the gesture.

Tests: `SelectToolTests` (Ctrl+click adds, Shift+click takes out, the reference taken out and added back, the reference
leaving the board, a Shift/Ctrl drag from a selected or unselected object, the marquee's order), `LassoToolTests`
(backmost first), `SelectAllAndUndoTests` (select all in order). The quality gate passes.
