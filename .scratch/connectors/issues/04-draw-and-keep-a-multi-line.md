# 04: Draw a multi-line or multi-arrow and keep it

**What to build:** Two new shape kinds. The Shape tool gains Multi-line and Multi-arrow beside Line and Arrow, each drawn
by one drag as a single segment. The result is shown, picked, deleted, undone, saved and reopened.

- A multi-line is its two ends plus ordered nodes between them, which are board positions; it has no angle. Drawing,
  hit-testing, reach and bounds follow the whole path. This ticket only makes single segments from the pointer, but the
  object, its drawing and its file form take any number of nodes.
- A multi-arrow's head is at its last end, along the last segment of non-zero length. Fill does not apply.
- Selected alone, it has a handle at each node and the rotation handle, and no resize handles. Dragging nodes is ticket
  05.
- The file gains the kinds `multiline` and `multiarrow`, with `x1`, `y1`, `x2`, `y2` as the two ends and `"pts"` for
  nodes between them. The format version is 2 only for a board that has a multi-line.

**Blocked by:** 01 (lines and arrows as their own kind of object).

**Status:** done

**Reference:** `.scratch/connectors/spec.md`, stories 2–4 and 21; "Domain", "Drawing with the Shape tool" and "File
format".

- [x] Both kinds are drawn from the Shape tool by one drag, with the same Shift and minimum-length rules as a line.
- [x] A path with several segments at any angle is drawn, hit-tested and bounded along its whole length.
- [x] A golden board with multi-lines that have nodes opens identically and re-saves the same.
- [x] A board without a multi-line is still written as version 1; if the warning of ticket 02 exists, version 2 counts as
      understood.
- [x] A new ADR records that a multi-line is the exception to ADR 0007.
- [x] `GLOSSARY.md` gains "Multi-line" and "Node"; `docs/product-spec.md` describes the two kinds and the new file keys.
- [x] Meets the Definition of Done of `.scratch/local-whiteboard/spec.md`.

## Comments

**2026-12-13, closing:** the Domain has a fourth shape type, `MultiLineObject`, holding every node as a board position
(ADR 0012). A board with one is written as version 2, and `BoardFile.NewestVersion` is 2. The golden board is
`multilines.localwhiteboard`. The quality gate passes, and the two new buttons, a drawn multi-arrow and its handles were
checked in the Release build. No UI-driver script was added; that is ticket 12.

Choices the ticket did not settle:

- The Fill box is not shown for a selection of only multi-lines, and they are saved with `"fill": false`.
- A multi-line whose `"pts"` are damaged is skipped and counted, as a damaged stroke is, rather than straightened.
- The buttons show `┌┘` and `↱`.

For later tickets:

- Rotating, moving and resizing several objects already carry the nodes; ticket 07 still has to test them. Marquee and
  lasso still pick a multi-line by its bounds.
- Pressing a node handle moves the whole line until ticket 05.
- Nothing limits the number of nodes yet. Ticket 05 should also settle what a file with more than 100 does.

**2026-12-13, changed after closing:** the owner decided that a line, arrow, multi-line or multi-arrow selected alone is
not rotated (ADR 0013). This replaces "and the rotation handle" above: there is none, the Turn buttons are greyed out,
and the rotation shortcuts and Ctrl+Up do nothing to it. With other objects it still rotates. Rotating a lone multi-line
there and back could leave it shifted, which this also removes. A multi-line's direction can't be changed until ticket
05.
