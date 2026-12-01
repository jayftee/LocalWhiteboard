# 08: Align groups

**What to build:** Align works with groups as items. A group aligns by its bounds (the upright box around its members'
bounds) and, when it moves, moves all its members by the same offset. A group can be the reference, which is then
outlined more heavily as a whole. A single selected group lines up with the box around every other outermost item on
the board, never with its own members. Align is greyed out when a single selected group is the only outermost item.

**Blocked by:** 04 (align objects), 05 (groups on the board).

**Status:** done

**Reference:** `.scratch/group-and-align/spec.md`, stories 21–24; ADR 0011.

- [x] A group as reference: the others line up with its bounds, and it does not move.
- [x] A group as a moved item keeps its members' positions relative to each other.
- [x] A single selected group aligns to everything else, excluding its own members.
- [x] A marquee picking groups and objects makes the backmost-member item the reference.
- [x] The workspace-edge refusal applies when a group's member would cross the edge.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-30, closing:** `SelectionCommands.PlanAlign` now works on picks: each selected object, or each selected group
with all its objects, nested groups included. With several picked, the target is the bounds of the reference
(`SelectionSet.ReferenceId`), object or group, and every other pick moves by the shift that lines its bounds up, all its
objects by the same amount. With one picked, the target is the box around every object not selected, so a group never
lines up with its own members. Picks already in line move nothing, and nothing is committed when nothing moves. The edge
check runs on the moved objects, so a member crossing the edge refuses the whole align. The ticket 05 stopgap that greyed
Align out with any group selected is gone.

The scene's reference is now decided by how many objects and groups are selected, not how many objects: `Reference` when
it is an object, `ReferenceGroupBounds` when it is a group, which the overlay outlines solid at 3 px around all its
members. One selected group has no reference outline.

Tests: `AlignGroupTests` (a group as reference, a moved group, a nested group, a single group, the marquee's reference,
the edge, the menu, the scene, an align that moves nothing), `SceneRendererTests` (the group reference outline),
`GroupCommandTests` (Align is offered with a group selected). The quality gate passes.
