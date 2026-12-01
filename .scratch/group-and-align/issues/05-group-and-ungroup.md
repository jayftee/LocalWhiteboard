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

**Status:** done

**Reference:** `.scratch/group-and-align/spec.md`, stories 1–6, 8, 10 and 11; ADR 0011; glossary "Group".

- [x] Group and ungroup through the key map and directly as a button calls them, with each refusal.
- [x] Nested groups: ungrouping removes one level.
- [x] Stacking order is unchanged by grouping and ungrouping, including when an outside object sits between members.
- [x] Undo and redo of grouping and ungrouping restore the groups and the objects.
- [x] Each group invariant is enforced by the board.
- [x] A click on any member selects the whole group; marquee and lasso pick whole groups.
- [x] Move, nudge, rotate, resize, arrange and property changes act on every member.
- [x] Ctrl+Shift+U no longer toggles underline; G and Shift+G still toggle snap.
- [x] `docs/product-spec.md` describes groups, and "a group" meaning several selected objects is reworded to "several
      objects".
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-30, closing:** the Domain has `Group` (an id and its member ids, objects or groups, in stacking order) and
`Grouping`, the board's groups, which never changes in place: `With`, `Ungrouped` (one level; the members take the
group's place in the group it was in), `OutermostOf`, `ObjectIdsIn`, `MembersOf`, `IsGroup`. Each history step holds the
grouping beside the objects, so undo and redo restore groups.

The board keeps the invariants two ways. `Board.Commit(objects, grouping)` checks the grouping and throws
`ArgumentException` when a group has fewer than two members, a member not on the board, or is inside itself, or when an
object or group is in two groups. `Board.Commit(objects)`, which every older command uses, keeps the groups of the objects
that stay: members that are gone are dropped, and a group left with one member dissolves into it. So until ticket 07
makes Delete, Cut and the eraser remove whole groups, removing one member of a group reshapes or dissolves it rather than
breaking the board.

In the Editor, the selection holds objects and groups as they are picked: a click, Shift/Ctrl+click, marquee or lasso
that reaches an object picks its outermost group (`EditorSession.OutermostIdOf`), and an object counts as selected when
its outermost group is (`IsSelected`), which is how moving, nudging, turning, resizing, arranging and the properties
panel come to act on every member. After every board change the selection is retargeted (`SelectionSet.Retarget`): each
id becomes its outermost group's, or is dropped. `SelectionCommands.Group` and `Ungroup` (Ctrl+Shift+G, Ctrl+Shift+U,
and buttons beside the stacking buttons, greyed out through `PanelState.CanGroup` and `CanUngroup`) are one undo step
each and leave the stacking order alone. The scene lists each selected group's bounds, which the overlay outlines dashed.

Until ticket 08: Align is greyed out while any group is selected, and a group as the reference is not yet drawn heavier.
Duplicate, paste and Ctrl+drag copy a group's members as loose objects until ticket 07.

Tests: `GroupingTests` (Domain), `GroupCommandTests` (session), `SceneRendererTests` (the group outline). The quality gate
passes.
