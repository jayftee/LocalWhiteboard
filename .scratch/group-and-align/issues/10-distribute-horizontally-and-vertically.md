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

**Status:** done

**Reference:** `.scratch/group-and-align/spec.md`, stories 30–37; glossary "Distribute", "Bounds".

- [x] Both directions are tested with objects of different sizes: equal gaps, ends unmoved, other coordinate unchanged.
- [x] The result is the same whatever the pick order.
- [x] Turned objects and thick lines are spaced by their bounds.
- [x] A group counts as one, moves as a whole and keeps its members' positions relative to each other.
- [x] Items that don't fit overlap by equal amounts.
- [x] Ties for an end and in the order along the axis are tested.
- [x] Distributing again, after a distribute that left no overlap, commits nothing.
- [x] Distribute is greyed out exactly when fewer than three objects or groups are selected, through the panel state.
- [x] Snap on does not change the result.
- [x] The stacking order is the same before and after.
- [x] One undo step per distribute; the workspace-edge refusal and its notice.
- [x] A UI-driver script runs both directions in the real app and checks the greyed-out state.
- [x] `docs/product-spec.md` describes Distribute.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-12-12, closing:** the Domain has `DistributeDirection` and `Distribution.ShiftsFor`, which takes the bounds of the
picks backmost first and says how far each moves; a shift of 0.01 or less is none. `SelectionCommands.Distribute` orders
the picks by stacking order, so ties follow it, and moves them the same way Align does, through one shared step.
`PanelState.CanDistribute` greys the Distribute menu out below three. In the App, the button sits after Align; being one
more button in a centred panel, it moved the fixed positions of the others by 17 pixels in `AppDriver.ps1`.

Tests: `DistributionTests` (Domain), `DistributeCommandTests` (session) and `Run-Distribute.ps1` (real app). The quality
gate passes. `Run-Distribute`, `Run-Actions`, `Run-Groups`, `Run-CopyPicture` and `Run-Cursors2` report nothing wrong;
the saved snapshots of `Run-Turning`, `Run-Turning2` and `Run-Handles` show the angles expected.
