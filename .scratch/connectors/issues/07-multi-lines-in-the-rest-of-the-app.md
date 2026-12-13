# 07: Multi-lines work with the rest of the app

**What to build:** Every existing command treats a multi-line sensibly.

- Rotating it with other objects rotates its nodes. Alone it is not rotated (ADR 0013), and Ctrl+Up does nothing to it.
- Resizing several objects scales its nodes with them.
- Marquee and lasso pick it by its path.
- Moving, nudging, aligning, distributing, grouping, duplicating, copying, pasting and erasing carry the whole path.
- Colour and width apply as to any line or arrow.

**Blocked by:** 05 (add and move nodes).

**Status:** ready-for-agent

**Reference:** `.scratch/connectors/spec.md`, "The rest of the app".

- [ ] Each command above is tested on a multi-line with nodes, with its undo.
- [ ] Marquee and lasso over the frame but clear of the path do not pick it.
- [ ] A group holding a multi-line resizes and turns it with the rest.
- [ ] `docs/product-spec.md` says how multi-lines turn and resize.
- [ ] Meets the Definition of Done of `.scratch/local-whiteboard/spec.md`.
