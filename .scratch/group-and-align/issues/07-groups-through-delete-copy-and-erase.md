# 07: Groups through delete, copy and erase

**What to build:** The commands that remove or copy objects keep groups whole.

- Delete and Cut remove every member of a selected group, and the group.
- The eraser removes the outermost item of every object its ring touches: touching one member erases the whole group.
- Copy and Paste, Duplicate, and copy by Ctrl+drag copy a group's members and its groups (nested ones too), all with new
  ids, so the copy is a new group.
- Double-clicking a text or note inside a group edits its words, as it does outside one.

**Blocked by:** 03 (copy by Ctrl+drag), 05 (groups on the board).

**Status:** done

**Reference:** `.scratch/group-and-align/spec.md`, stories 9, 12 and 13.

- [x] Delete and Cut remove whole groups, and one undo brings back the members and the group.
- [x] The eraser touching one member erases the whole outermost group.
- [x] Copy/Paste, Duplicate and Ctrl+drag make new groups with new ids, nested groups included, and select them.
- [x] Double-click edits a text or note inside a group; the group remains afterwards.
- [x] `docs/product-spec.md` describes how these commands treat groups.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-30, closing:** Delete and Cut already removed whole groups once ticket 05 made the selection hold outermost
groups: every member is selected, and the commit leaves no group behind. Tests now pin that down, with the undo.

The eraser now removes everything in the outermost group of each object its ring touches (`EraseGesture`, using the board's
groups as they were when the erase began).

Copying goes through `Copies` (Editor), the objects being copied and the groups wholly among them (`Grouping.Within`,
Domain). `Renewed(move)` gives every object and group a new id and points the groups at the new members; `WithNewIds()`
does so in place, and `Moved(move)` moves them keeping ids. Duplicate and Paste renew with the 24-unit offset (Paste
renews again for each paste); the Ctrl+drag gesture renews once at the press and moves the copies as the pointer goes.
`SelectionCommands.AddAndSelect(Copies)` commits the new objects and groups together, so a refusal at the edge or on a
full board adds neither, and selects the new outermost groups and loose objects.

A double-click on a text or note inside a group already edited it; the group stays. Emptying such a text removes it, and
a group of two then dissolves into its other member, through the commit that keeps groups sound.

Tests: `GroupCopyAndEraseTests` (session), `GroupingTests` (`Within`). The quality gate passes.
