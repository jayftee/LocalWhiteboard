# 10: Distribute horizontally and vertically

**What to build:** Two commands that space the selection evenly, so the gaps between neighbours are equal.

- A **Distribute ▾** menu sits beside **Align ▾** in the actions panel: Distribute Horizontally, Distribute Vertically.
  It has no keys. Its icons are drawn in the app's own style, and the button's icon dims when it is disabled.
- Distribute needs three or more selected objects or groups. A group counts as one, however many members it has, and
  moves all its members by the same offset. It is greyed out with fewer than three.
- Bounds, not frames: a turned object is spaced by its upright box as drawn, a thick line by its painted edge.
- The two ends stay where they are. Horizontally, the first end is the one whose bounds reach furthest left, and the
  last is, of the others, the one whose bounds reach furthest right. Vertically, top and bottom in the same way. A tie
  goes to the backmost for the first end and to the frontmost for the last.
- The rest keep their order along the axis, by the middles of their bounds (a tie puts the backmost first), and move so
  that every gap between neighbours is the same.
- When they are too big to fit between the ends without overlapping, neighbours overlap by the same amount. There is no
  warning.
- Only the axis being distributed changes: Horizontally never moves anything up or down, Vertically never left or right.
- The reference and the pick order make no difference.
- Stacking order does not change: what is drawn over what stays as it was, overlapping or not.
- Snap is not applied. Each distribute is one undo step; a distribute that moves nothing commits nothing.
- A distribute that would put anything past the workspace edge is refused, as a whole, with Duplicate's warning.

**Blocked by:** none (04 and 08 are done).

**Status:** ready-for-agent

**Reference:** `.scratch/group-and-align/spec.md`, stories 30–37; glossary "Distribute", "Bounds".

- [ ] Both directions are tested with objects of different sizes: equal gaps, ends unmoved, other coordinate unchanged.
- [ ] The result is the same whatever the pick order.
- [ ] Turned objects and thick lines are spaced by their bounds.
- [ ] A group counts as one, moves as a whole and keeps its members' positions relative to each other.
- [ ] Items that don't fit overlap by equal amounts.
- [ ] Ties for an end and in the order along the axis are tested.
- [ ] Distributing again, after a distribute that left no overlap, commits nothing.
- [ ] Distribute is greyed out exactly when fewer than three objects or groups are selected, through the panel state.
- [ ] Snap on does not change the result.
- [ ] The stacking order is the same before and after.
- [ ] One undo step per distribute; the workspace-edge refusal and its notice.
- [ ] A UI-driver script runs both directions in the real app and checks the greyed-out state.
- [ ] `docs/product-spec.md` describes Distribute.
- [ ] Meets the spec's Definition of Done.
