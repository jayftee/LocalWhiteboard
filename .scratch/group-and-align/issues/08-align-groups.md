# 08: Align groups

**What to build:** Align works with groups as items. A group aligns by its bounds (the upright box around its members'
bounds) and, when it moves, moves all its members by the same offset. A group can be the reference, which is then
outlined more heavily as a whole. A single selected group lines up with the box around every other outermost item on
the board, never with its own members. Align is greyed out when a single selected group is the only outermost item.

**Blocked by:** 04 (align objects), 05 (groups on the board).

**Status:** ready-for-agent

**Reference:** `.scratch/group-and-align/spec.md`, stories 21–24; ADR 0011.

- [ ] A group as reference: the others line up with its bounds, and it does not move.
- [ ] A group as a moved item keeps its members' positions relative to each other.
- [ ] A single selected group aligns to everything else, excluding its own members.
- [ ] A marquee picking groups and objects makes the backmost-member item the reference.
- [ ] The workspace-edge refusal applies when a group's member would cross the edge.
- [ ] Meets the spec's Definition of Done.

## Comments
