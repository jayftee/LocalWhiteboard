---
status: accepted
---

# Groups keep the stacking order and have no angle

**The model.** A group is saved with the board as a list of its members (objects or other groups) and nothing else:
- it has **no angle** of its own, so its selection box is always its upright bounds;
- it has **no place in the stacking order** of its own. Grouping and ungrouping leave every object where it was in the
  stack, so a group's members need not be next to each other, and an object outside the group can sit between them.

**Why.** Both choices keep a group a pure joining of objects that are already fully described by their own frame and angle
(ADR 0007):
- rotating or resizing a group acts on its members exactly as it does on several selected objects, so there is no second
  set of transform rules;
- grouping never changes how the board looks, so it can't hide or uncover anything;
- alignment uses upright bounds anyway, so a turned group box would only be drawn, never used.

The alternatives were a group that keeps its own turned box (an angle in the file, and a resize along its turned sides),
and a group that pulls its members together in the stack when it is made (changing what is drawn over what).

## Consequences

- **A group's box changes shape when it rotates.** After a rotation it is the upright box around the turned members, and
  the next rotation turns about that box's middle.
- **Arrange acts on the members.** Bringing a group forward or backward moves its members as several selected objects
  move today. Bringing it to the front or back is what gathers them into one block.
- **A group's place, when one is needed** (to order what a marquee picks), is that of its backmost member.
- **Members are fixed.** Nothing joins or leaves a group except by ungrouping and grouping again. The eraser and Delete
  remove a whole group.
