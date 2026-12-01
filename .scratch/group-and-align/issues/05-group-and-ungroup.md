# 05: Group and ungroup

**What to build:** Groups on the board, made and taken apart from keys and buttons, and picked and acted on as one.

- Ctrl+Shift+G, and a Group button beside the stacking buttons, join the selected objects and groups into one group,
  which becomes the only selected item. Refused with fewer than two selected items.
- Ctrl+Shift+U, and an Ungroup button, replace each selected group by its members, one level only; they stay selected,
  in stacking order. Binding Ctrl+Shift+U ends its fall-through to underline.
- Groups can contain groups. A group's members are fixed (glossary "Group").
- Grouping and ungrouping never change the stacking order (ADR 0011). Each is one undo step, and undo and redo restore
  groups: a snapshot holds groups as well as objects.
- The board refuses a commit that would break a group invariant: fewer than two members, a missing member, an item in
  two groups, or a group inside itself.
- Clicking any member, Shift/Ctrl+clicking, the marquee and the lasso pick the outermost item: the whole group.
- A selected group is outlined by its bounds, and its selection box is its upright bounds.
- Moving, nudging, rotating, resizing, the arrange commands and the properties panel act on the member objects of the
  selected items, as on several selected objects. After a rotation, the box is the upright box around the turned members.
- In pick order, a group's place is that of its backmost member.
- Group is greyed out with fewer than two selected items; Ungroup with no selected group. Tooltips name the keys.

Groups are not saved yet (ticket 06); Delete, copying and the eraser are ticket 07.

**Blocked by:** 01 (ordered selection), 02 (marquee and lasso adding).

**Status:** ready-for-agent

**Reference:** `.scratch/group-and-align/spec.md`, stories 1–6, 8, 10 and 11; ADR 0011; glossary "Group".

- [ ] Group and ungroup through the key map and directly as a button calls them, with each refusal.
- [ ] Nested groups: ungrouping removes one level.
- [ ] Stacking order is unchanged by grouping and ungrouping, including when an outside object sits between members.
- [ ] Undo and redo of grouping and ungrouping restore the groups and the objects.
- [ ] Each group invariant is enforced by the board.
- [ ] A click on any member selects the whole group; marquee and lasso pick whole groups.
- [ ] Move, nudge, rotate, resize, arrange and property changes act on every member.
- [ ] Ctrl+Shift+U no longer toggles underline; G and Shift+G still toggle snap.
- [ ] `docs/product-spec.md` describes groups, and "a group" meaning several selected objects is reworded to "several
      objects".
- [ ] Meets the spec's Definition of Done.

## Comments
