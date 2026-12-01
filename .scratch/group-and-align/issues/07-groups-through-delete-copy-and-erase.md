# 07: Groups through delete, copy and erase

**What to build:** The commands that remove or copy objects keep groups whole.

- Delete and Cut remove every member of a selected group, and the group.
- The eraser removes the outermost item of every object its ring touches: touching one member erases the whole group.
- Copy and Paste, Duplicate, and copy by Ctrl+drag copy a group's members and its groups (nested ones too), all with new
  ids, so the copy is a new group.
- Double-clicking a text or note inside a group edits its words, as it does outside one.

**Blocked by:** 03 (copy by Ctrl+drag), 05 (groups on the board).

**Status:** ready-for-agent

**Reference:** `.scratch/group-and-align/spec.md`, stories 9, 12 and 13.

- [ ] Delete and Cut remove whole groups, and one undo brings back the members and the group.
- [ ] The eraser touching one member erases the whole outermost group.
- [ ] Copy/Paste, Duplicate and Ctrl+drag make new groups with new ids, nested groups included, and select them.
- [ ] Double-click edits a text or note inside a group; the group remains afterwards.
- [ ] `docs/product-spec.md` describes how these commands treat groups.
- [ ] Meets the spec's Definition of Done.

## Comments
