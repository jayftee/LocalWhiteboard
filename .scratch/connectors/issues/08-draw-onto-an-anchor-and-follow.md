# 08: Draw a line onto an anchor, and it follows the object

**What to build:** A line or arrow of any of the four kinds can be drawn attached to an object, and stays attached.

- Rectangle, ellipse, diamond, note, text and picture have an anchor at the middle of each side of the frame, turned
  with the object. A triangle has its top corner, the middle of each slanted side and the middle of its base. Strokes,
  lines, arrows and groups have none; an object inside a group can be attached to.
- While a start or end is being drawn and comes within 12 screen px of an anchor, it jumps onto it and the anchor is
  highlighted; farther than that lets go. Releasing while snapped attaches the end. The nearer anchor wins, and at equal
  distance the frontmost object's. An object's anchors are shown while the start or end is within that distance of its
  bounds.
- Anchor snap works with Snap to grid on or off, and wins over it. Shift's 15° constraint applies only when neither end
  attaches. Both ends may attach to one object, on different anchors.
- Following: after any change to an object, every attached end is put back on its anchor, live during a gesture and as
  part of the same undo step. The other nodes stay, unless both ends move by the same offset, which moves the whole path.
- Moving or nudging a line detaches each end whose object is not moving with it.
- The file gains `"from"` and `"to"`, written only for attached ends: `{ "id": "<object id>", "at":
  "top|right|bottom|left" }`. A board with an attached end is version 2. An attachment to an unknown object is dropped on
  reading.

**Blocked by:** 04 (draw and keep a multi-line).

**Status:** done

**Reference:** `.scratch/connectors/spec.md`, stories 12, 13, 15–17, 20 and 21; "Anchors" and "File format".

- [x] Each kind of object has the anchors listed, in the right places when turned.
- [x] Snapping is tested just inside and just outside the distance, at more than one zoom, with Snap to grid on, and
      between two anchors in reach.
- [x] Dragging or nudging an attached object moves the attached end, live, and one undo restores both.
- [x] Nodes stay put when one end follows; the whole path moves when both ends move by the same offset.
- [x] Moving a line away detaches it.
- [x] A golden board with attached lines opens identically and re-saves the same.
- [x] `GLOSSARY.md` defines "Anchor" as above; `docs/product-spec.md` describes anchors and the new file keys.
- [x] Meets the Definition of Done of `.scratch/local-whiteboard/spec.md`.

## Comments

**2026-12-13, closing:** Objects list their anchors, the four line kinds share a `LinkObject` base that holds the
attachments, and `Following` runs on every commit and on a gesture's working copy. The quality gate passes. Nothing was
checked in the running app; ticket 12 should cover it.

Choices the ticket did not settle:

- Dragging an attached end handle or end node detaches that end, or following would pull it back. Snapping during that
  drag is ticket 09.
- A copy of a line has both ends free until ticket 11 joins copies.
- Removing an object frees the ends that were on it, so that no line names a missing object. Ticket 10 still tests it
  for every command.
- With the start on an anchor, the pointer has to move more than 4 screen px, or a slip on a click would leave a line.
- A multi-line's nodes stay when moving the whole path would take it past the workspace edge.
- Opening a file moves nothing: an end saved off its anchor goes back on it at the next change.
- Anchors show from the press, not while the pointer only hovers before drawing.

