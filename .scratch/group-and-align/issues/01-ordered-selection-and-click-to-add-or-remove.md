# 01: Ordered selection, and Shift+click or Ctrl+click to add or remove one object

**What to build:** The selection keeps the order its objects were picked in, and that order survives removals. With the
Select tool, Shift+click or Ctrl+click on an unselected object adds it to the end of the selection; on a selected object it
takes it out. The first object in the selection is the reference (glossary), even if nothing draws it yet.

A Shift+ or Ctrl+press on an unselected object adds it at once, so a drag that follows moves the whole selection with it.
A Shift+ or Ctrl+press on a selected object takes it out on release, only if the pointer did not move; if it moved, the
selection was moved and stays as it was. Handle drags keep their own Shift meaning.

A marquee, lasso and select all still replace the selection, and add what they pick in stacking order, backmost first.

**Blocked by:** None (can start immediately).

**Status:** ready-for-agent

**Reference:** `.scratch/group-and-align/spec.md`, stories 15, 19 and 20, and "Selection" and "Pointer" under
Implementation Decisions.

- [ ] The selection's order is the order of picking, and stays so after removals followed by adds.
- [ ] Shift+click and Ctrl+click add an unselected object and remove a selected one; a click without either still selects
      only what was clicked.
- [ ] A Shift/Ctrl+press on an unselected object followed by a drag moves the whole selection including it.
- [ ] A Shift/Ctrl+press on a selected object followed by a drag moves the selection and removes nothing.
- [ ] When the reference leaves the selection (removed, deleted, undone away), the next object becomes the reference.
- [ ] Marquee, lasso and select all pick backmost first.
- [ ] `docs/product-spec.md` sections 2.3 and 2.14 describe adding and removing with Shift and Ctrl.
- [ ] Meets the spec's Definition of Done.

## Comments
