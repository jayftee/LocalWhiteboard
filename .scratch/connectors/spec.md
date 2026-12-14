# Spec: Connectors

**Status:** needs-triage

Background documents: `docs/product-spec.md`, `GLOSSARY.md` (Shape, Handle, Anchor, Bounds, Snap, Group) and ADR 0007.

## Problem Statement

People draw flowcharts and diagrams on the board, and join their boxes with lines and arrows. A line can only be straight,
so a link that has to turn corners has to be built from several lines placed by eye. Nothing ties an end to the box it
points at: move the box and every line to it has to be drawn or adjusted again.

## Solution

- **Straight lines and straight arrows** stay as they are today: one segment, at any angle.
- **Multi-lines and multi-arrows**: two new free-form shapes, a path of straight segments at any angle, meeting at nodes.
  A node can be moved, added with Alt+click and removed with Ctrl+Alt+click.
- **Anchors**: spots on an object that the start or end of any of these four snaps to when it comes near, and stays
  attached to. When the object moves, resizes or turns, the end goes with it.

## User Stories

### Kinds
1. As a board user, I want straight lines and arrows to keep working as they do now, so that simple links stay simple.
2. As a board user, I want to draw a multi-line or a multi-arrow from the Shape tool by clicking its start and each node,
   or by dragging from its start to its end for a single segment, so that I can lay out the whole path as I go.
3. As a board user, I want each segment of a multi-line to run at any angle, so that I can draw whatever path I like.
4. As a board user, I want a multi-arrow's head to point along its last segment, so that it shows which object it arrives
   at.

### Nodes
5. As a board user, I want to select a multi-line and see its nodes, so that I know what I can move.
6. As a board user, I want to drag a node, taking the two segments that meet there with it, so that I can reshape the
   path.
7. As a board user, I want Alt+click on a selected multi-line to add a node where I clicked, so that I can bend the path
   there.
8. As a board user, I want Ctrl+Alt+click on a node of a selected multi-line to remove it, so that I can take out a bend I don't need.
9. As a board user, I want the first and last nodes never to be removed this way, so that I can't shorten or destroy a
   line by accident.
10. As a board user, I want Shift while dragging a node to hold right angles, so that I can draw square diagrams when I
    want them.
11. As a board user, I want adding, removing and moving a node each to be one undo step, so that I can take any of them
    back.

### Anchors
12. As a board user, I want to see an object's anchors when I bring a start or end near it, so that I know where it can
    attach.
13. As a board user, I want a start or end that comes within reach of an anchor to snap to it by itself, while I draw or
    drag, so that I don't have to aim exactly and I see the attachment before I let go.
14. As a board user, I want to drag an attached end away to detach it, or onto another anchor to move it there, so that I
    can re-link a diagram.
15. As a board user, I want an attached line to follow its object when I move, nudge, resize, turn, align or distribute
    it, so that my diagram stays joined.
16. As a board user, I want to see the line follow while I am still dragging the object, so that I know what I will get.
17. As a board user, I want the nodes I placed to stay put when an end follows its object, so that my path isn't
    rearranged.
18. As a board user, I want deleting or erasing an object to leave its lines where they are, detached, so that I don't
    lose them with it.
19. As a board user, I want copies of two objects and the line between them to be joined to each other, so that a
    duplicated diagram works like the original.
20. As a board user, I want dragging a line away from its objects to detach it, so that an explicit move always does what
    it looks like.

### Keeping the board
21. As a board user, I want multi-lines and attached ends saved in the board file and the autosave, so that they are there
    when I open the board again.
22. As a board user, I want to be warned when a board was saved by a newer version of the app, so that I don't lose
    content by saving it with an older one.

## Implementation Decisions

### Terms
- A **straight line** or **straight arrow** is today's line or arrow.
- A **multi-line** or **multi-arrow** is a path of one or more straight segments. What is said of multi-lines holds for
  multi-arrows.
- A **node** is where two segments of a multi-line meet, or one of its two ends.
- An **anchor** is a spot on an object that the start or end of a line or arrow snaps and attaches to.
- A **shape handle** is a handle on an object's selection box. The glossary uses "Anchor" today for the point that stays
  put during a resize; that is the opposite shape handle, and is called so from now on, which leaves "anchor" with the
  one meaning above.

### Domain
- The shape kinds become eight: today's six, multi-line and multi-arrow.
- Lines and arrows of all four kinds have, for each end, an optional attachment: the object's id and one of its anchors.
- A multi-line also has its ordered nodes between the two ends. Nodes are positions on the board, and it has no angle of
  its own.
- A multi-arrow's head is at its last end, along the last segment of non-zero length. Fill does not apply.
- Hit-testing, reach and bounds follow the whole path, not the frame between the two ends.
- A multi-line holds at most 100 nodes between its ends. Adding one more is refused with a notice.

### Anchors
- Rectangle, ellipse, diamond, note, text and picture have four: the middle of each side of the frame, turned with the
  object. A triangle has four: its top corner, the middle of each slanted side and the middle of its base.
- Strokes, lines, arrows and groups have none. An object inside a group can still be attached to.
- **Automatic snap**: while the start or end of a line or arrow is being drawn or dragged and comes within 12 screen px of
  an anchor, it jumps onto that anchor, which is highlighted. Moving farther than that lets go. Releasing while snapped
  attaches the end. With two anchors in reach, the nearer one wins, and at equal distance the frontmost object's.
- An object's anchors are shown while such a start or end is within that distance of its bounds, also between the clicks
  of a multi-line.
- Anchor snap works whether Snap to grid is on or off, and wins over it. The distance is on screen, so it feels the same
  at every zoom.
- Both ends may attach to the same object, on different anchors.
- When an object moves, only the attached end goes with it. The other nodes stay, unless both ends move by the same
  offset, which moves the whole path. Objects are never avoided.

### Editing with the Select tool
- A straight line or arrow that is the only thing selected has its two end handles, as today. They can now be dragged
  anywhere, not only along the line, and snap to anchors.
- A line, arrow, multi-line or multi-arrow that is the only thing selected is not rotated: it has no rotation handle, and
  the rotate buttons, the rotation shortcuts and Ctrl+Up do nothing to it. With other objects it rotates with them.
- A multi-line that is the only thing selected has a handle at each node. It has no resize or rotation
  handles, and segments have no handles: a segment is reshaped by moving the nodes at its two ends.
- **Alt+click on a segment** of that multi-line, away from its nodes, adds a node there.
- **Ctrl+Alt+click on a node** between the ends removes it and joins its two neighbours with one segment. The ends are
  never removed. Ctrl+Alt+click elsewhere on that multi-line does nothing, so a near miss neither changes the path nor
  takes the line out of the selection.
- Neither does anything special on a multi-line that is not the only thing selected.
- There is no selected node: a node is pressed and dragged, and no key acts on one.
- **Dragging a node** moves that node alone; the two segments that meet there follow. The end nodes snap to anchors.
- **Shift while dragging a node**: a node between two segments takes the nearer of the two places that make one segment
  horizontal and the other vertical. An end node holds its segment to a multiple of 15°, as drawing a line does.
- Each add, remove and drag is one undo step. Escape cancels a drag.
- Alt changes nothing on straight lines or other objects. Shift+click, Ctrl+click and Ctrl+drag keep their meanings.

### Drawing with the Shape tool
- The tool gains Multi-line and Multi-arrow beside Line and Arrow. Each is drawn click by click: a click places the start
  and each further click a node, the last segment follows the pointer, and nothing is on the board until the line is
  finished.
- A double-click places the last node and finishes the line, and so does Enter, at the last node placed. A click that
  snaps onto an anchor, other than the first, finishes it there. A tap is a click and a double-tap a double-click.
- Escape drops the line and Backspace takes back the last node placed.
- Changing tool or shape kind finishes the line, as does anything else that saves the board or changes it.
- A first press that is dragged draws a single segment at once, as a line is drawn.
- A line 4 screen px long or less is not kept, and one past the node limit is refused with a notice.
- A start or end drawn on an anchor is attached there; the nodes between never are. By a drag, Shift's 15° constraint
  applies only when neither end attaches; click by click, it holds each segment unless its far end is on an anchor.

### The rest of the app
- **Following**: after any change to an object, every attached end is put back on its anchor, live during a gesture
  and as part of the same undo step.
- **Delete, Cut, eraser**: removing an attached object detaches the end where it is.
- **Duplicate, Copy, Paste, Ctrl+drag**: when both a line and the object are copied, the copy attaches to the copy.
  Otherwise that end of the copy is free.
- **Move and nudge**: moving a line detaches each end whose object is not moving with it.
- **Align and Distribute** do not move attached lines, which follow their objects, and do not count them as items.
- **Turning a multi-line** with other objects turns its nodes. Ctrl+Up does nothing to it, as it has no single
  direction. Attached ends follow their objects in every case.
- **Resizing several objects** scales the nodes with them.
- **Snap to grid**: free ends and nodes snap, a new node included; attached ends never do.
- **Marquee and lasso** pick a multi-line by its path.
- **Properties**: colour and width apply as to any line or arrow.

### File format (`docs/product-spec.md` section 4)
- `kind` gains `multiline` and `multiarrow`. For all four kinds, `x1`, `y1`, `x2`, `y2` are the two ends.
- `"from"` and `"to"`, written only for attached ends: `{ "id": "<object id>", "at": "top|right|bottom|left" }`.
- `"pts"`, written for a multi-line with nodes between its ends: `[[x, y], …]`.
- The format version becomes 2 only for a board that has a multi-line or an attached end; other boards stay 1.
- Reading is lenient: an attachment to an unknown object is dropped.
- A file whose version is higher than the app understands opens with a warning that saving it may lose content.
  Releases up to 1.2.0 have no such warning: they leave multi-lines out, counting them as damaged, and forget
  attachments. Saving there loses both.

### Docs
- `docs/product-spec.md` gains the two kinds, anchors, the new clicks in the keys table and the new file keys.
- A new ADR records that a multi-line is the exception to ADR 0007: its nodes are board positions and it has no angle.
- `GLOSSARY.md` gains "Multi-line", "Node" and "Shape handle", redefines "Anchor" as above, and drops "Anchor" from the
  words to avoid where that no longer holds. `docs/product-spec.md` says "opposite shape handle" where it says "anchor".

## Testing Decisions

- The seams are those of the main spec: the **Editor session façade** first, driven by pointer and key input with fake
  ports; then the **Domain** API (node edits, attachments); then **Persistence**; then the **UI-driver** scripts.
- Anchor snap is tested just inside and just outside the distance, at more than one zoom, with Snap to grid on, and
  between two anchors in reach.
- Adding, removing and dragging nodes are tested, with and without Shift, and at attached ends.
- Alt+click and Ctrl+Alt+click are tested on a node, a segment and an end, on a selected and an unselected multi-line,
  and at the node limit.
- A staircase of three steps is built in one session test, using Alt+click and Shift+drags.
- Following is tested for every command that changes an object, with its undo and redo.
- Golden boards with multi-lines and attached lines are checked in: they open identically and re-save the same.
- The quality gate and the **Definition of Done for every ticket** of the main spec (`.scratch/local-whiteboard/spec.md`)
  apply to every ticket here.

## Out of Scope

- Curved segments.
- Dragging a segment as a whole.
- A selected node, and keys that act on one.
- A click that adds a right-angle step by itself.
- Turning a straight line into a multi-line, or the reverse.
- Choosing a route automatically, or avoiding other objects.
- Labels that belong to a line.
- Anchors anywhere else than the four listed, and ones a person adds.
- Attaching to strokes, groups or other lines.
- Choosing other arrow heads, or a head at both ends.
