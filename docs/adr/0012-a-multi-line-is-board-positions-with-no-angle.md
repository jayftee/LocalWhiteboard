---
status: accepted
---

# A multi-line is board positions, with no angle

**The model.** A multi-line or multi-arrow is its two ends and the nodes between them, all of them positions on the board.
It has no angle. This is the exception to [ADR 0007](0007-objects-are-a-frame-plus-an-angle.md).

**Why.** A multi-line is edited by its nodes: each one is seen, dragged, snapped to the grid and, at its ends, attached
where it appears. Kept in the frame of a rotated object, every node would have to be rotated to be shown and rotated back
to be changed, and moving one node would move the middle of the frame, and with it every other node.

## Consequences

- **Rotating rewrites every node.** Repeated rotations can drift by rounding, which for other objects they can't.
- **Rotating back need not bring it back.** Alone, it rotates about the middle of the box around its nodes, and that box
  has another middle once they have moved. So rotating by 15° and then by -15° can leave it shifted, as it can a
  selection of several objects.
- **Nothing to stand upright.** Ctrl+Up does nothing to a multi-line, and its selection box is upright.
- **Resizing several objects scales the nodes.** A multi-line selected alone has a handle on each node in place of the
  resize handles.
- **Its frame is the box around its nodes,** and hit-testing, reach and bounds follow the path.
