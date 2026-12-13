# 07: Multi-lines work with the rest of the app

**What to build:** Every existing command treats a multi-line sensibly.

- Rotating it with other objects rotates its nodes. Alone it is not rotated (ADR 0013), and Ctrl+Up does nothing to it.
- Resizing several objects scales its nodes with them.
- Marquee and lasso pick it by its path.
- Moving, nudging, aligning, distributing, grouping, duplicating, copying, pasting and erasing carry the whole path.
- Colour and width apply as to any line or arrow.

**Blocked by:** 05 (add and move nodes).

**Status:** done

**Reference:** `.scratch/connectors/spec.md`, "The rest of the app".

- [x] Each command above is tested on a multi-line with nodes, with its undo.
- [x] Marquee and lasso over the frame but clear of the path do not pick it.
- [x] A group holding a multi-line resizes and turns it with the rest.
- [x] `docs/product-spec.md` says how multi-lines turn and resize.
- [x] Meets the Definition of Done of `.scratch/local-whiteboard/spec.md`.

## Comments

**2026-12-13, closing:** Most commands already carried the nodes, through `MultiLineObject`'s own move, rotation and
resize; they now have tests with their undo. Marquee and lasso did pick by bounds: each object now answers for itself
(`IsTouchedBy`, `IsCaughtBy`), and a multi-line answers by its path. The quality gate passes. Nothing was checked in the
running app; ticket 12 should cover it.

Choices the ticket did not settle:

- A marquee allows for the line width, a lasso judges the middle of the line, as it does for a stroke's points.
- Neither counts the wings of a multi-arrow's head, as a click and the eraser don't.
