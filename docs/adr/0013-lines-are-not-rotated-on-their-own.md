---
status: accepted
---

# Lines and multi-lines are not rotated on their own

**The rule.** A line, arrow, multi-line or multi-arrow that is the only thing selected has no rotation handle, and the
Turn buttons, the rotation shortcuts and Ctrl+Up do nothing to it. As part of a group, or one of several selected
objects, it rotates with the rest.

**Why.** Its direction is set by its ends, which are dragged, so rotating it adds little. A multi-line rotates about the
middle of the box around its nodes, and that box has another middle once they have moved, so rotating it and then back
could leave it shifted. It still rotates with other objects because a diagram would come apart if its lines stayed behind.

## Consequences

- **A line saved with an angle keeps it** ([ADR 0007](0007-objects-are-a-frame-plus-an-angle.md)), until one of its ends
  is dragged.
- **A multi-line's direction can't be changed until its nodes can be dragged.**
- **Rotating several objects there and back can still shift them,** multi-lines included.
