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

**Status:** ready-for-agent

**Reference:** `.scratch/connectors/spec.md`, stories 2–4 and 21; "Domain", "Drawing with the Shape tool" and "File
format".

- [ ] Both kinds are drawn from the Shape tool by one drag, with the same Shift and minimum-length rules as a line.
- [ ] A path with several segments at any angle is drawn, hit-tested and bounded along its whole length.
- [ ] A golden board with multi-lines that have nodes opens identically and re-saves the same.
- [ ] A board without a multi-line is still written as version 1; if the warning of ticket 02 exists, version 2 counts as
      understood.
- [ ] A new ADR records that a multi-line is the exception to ADR 0007.
- [ ] `GLOSSARY.md` gains "Multi-line" and "Node"; `docs/product-spec.md` describes the two kinds and the new file keys.
- [ ] Meets the Definition of Done of `.scratch/local-whiteboard/spec.md`.
