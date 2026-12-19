# 10: Attached ends stay right through every other change

**What to build:** A diagram stays joined, whatever is done to it.

- Ends follow their objects through resize, resize of several objects, turn, Ctrl+Up, align, distribute, group resize
  and any other change to an object, live during a gesture and in the same undo step.
- Align and Distribute do not move attached lines, and do not count them as items.
- Turning a line never takes an attached end off its anchor.
- Delete, Cut and the eraser leave the lines of a removed object where they are, with that end detached.
- Snap to grid never moves an attached end.

**Blocked by:** 07 (multi-lines in the rest of the app), 08 (draw onto an anchor and follow).

**Status:** done

**Reference:** `.scratch/connectors/spec.md`, stories 15, 16 and 18; "The rest of the app".

- [x] Every command that changes an object is tested with attached lines, with its undo and redo.
- [x] Align and Distribute with attached lines in the selection give the same object places as without them.
- [x] Removing an object detaches, and undo restores both the object and the attachment.
- [x] Removing an object and its line together removes both.
- [x] `docs/product-spec.md` says what each command does to attached lines.
- [x] Meets the Definition of Done of `.scratch/local-whiteboard/spec.md`.

## Comments

Done. Following already covered most changes through `Board.Commit` and the gestures' working copy. What changed:

- Align and Distribute leave attached lines to follow and do not count them: an attached line, or a group made only of
  attached lines, is never an item or the reference.
- Aligning one object to everything else leaves out the lines attached to it. Before, it moved towards its own lines a
  little further on every press.
- Ctrl+Up points a line with one attached end right from that end, and leaves a line attached at both ends as it is.

Every object-changing command is tested with attached lines, with undo and redo. `docs/product-spec.md` and the
glossary are updated. The quality gate passes.

Left as it is: an attached line inside a group that also holds other objects still counts in that group's bounds, and
moves with the group before its attached ends go back to their anchors.
