# 06: Remove nodes and hold right angles

**What to build:** The rest of node editing on a multi-line that is the only thing selected.

- Ctrl+Alt+click on a node between the ends removes it and joins its two neighbours with one segment. The ends are never
  removed. Ctrl+Alt+click elsewhere on that multi-line does nothing: the path is unchanged and the line stays selected.
- Shift while dragging a node between two segments puts it at the nearer of the two places that make one segment
  horizontal and the other vertical. Shift while dragging an end node holds its segment to a multiple of 15°.

**Blocked by:** 05 (add and move nodes).

**Status:** ready-for-agent

**Reference:** `.scratch/connectors/spec.md`, stories 8–11; "Editing with the Select tool" and "Testing Decisions".

- [ ] Ctrl+Alt+click on a node between the ends removes it, as one undo step.
- [ ] Ctrl+Alt+click on an end, a segment or an unselected multi-line removes nothing.
- [ ] Shift+drag holds right angles on a middle node and 15° on an end node.
- [ ] A staircase of three steps is built in one session test, using Alt+click and Shift+drags.
- [ ] Shift+click, Ctrl+click and Ctrl+drag keep their meanings.
- [ ] `docs/product-spec.md` has Ctrl+Alt+click in the keys table.
- [ ] Meets the Definition of Done of `.scratch/local-whiteboard/spec.md`.
