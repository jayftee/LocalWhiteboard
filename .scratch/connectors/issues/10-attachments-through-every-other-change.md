# 10: Attached ends stay right through every other change

**What to build:** A diagram stays joined, whatever is done to it.

- Ends follow their objects through resize, resize of several objects, turn, Ctrl+Up, align, distribute, group resize
  and any other change to an object, live during a gesture and in the same undo step.
- Align and Distribute do not move attached lines, and do not count them as items.
- Turning a line never takes an attached end off its anchor.
- Delete, Cut and the eraser leave the lines of a removed object where they are, with that end detached.
- Snap to grid never moves an attached end.

**Blocked by:** 07 (multi-lines in the rest of the app), 08 (draw onto an anchor and follow).

**Status:** ready-for-agent

**Reference:** `.scratch/connectors/spec.md`, stories 15, 16 and 18; "The rest of the app".

- [ ] Every command that changes an object is tested with attached lines, with its undo and redo.
- [ ] Align and Distribute with attached lines in the selection give the same object places as without them.
- [ ] Removing an object detaches, and undo restores both the object and the attachment.
- [ ] Removing an object and its line together removes both.
- [ ] `docs/product-spec.md` says what each command does to attached lines.
- [ ] Meets the Definition of Done of `.scratch/local-whiteboard/spec.md`.
