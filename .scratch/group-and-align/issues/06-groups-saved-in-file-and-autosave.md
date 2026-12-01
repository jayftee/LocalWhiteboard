# 06: Groups are saved in the board file and the autosave

**What to build:** A board's groups are written to and read from the file, so they survive closing, reopening and an
autosave restore.

- A top-level `"groups"` array, written only when the board has groups:
  `"groups": [ { "id": "…", "members": ["<object or group id>", …] } ]`. The format version stays 1.
- Reading is lenient: a member id that is unknown, or already a member of an earlier group, is dropped; a group left
  with fewer than two members, or one that would contain itself, is dropped and counted as a skipped object is.
- The autosave carries groups the same way.

**Blocked by:** 05 (groups on the board).

**Status:** done

**Reference:** `.scratch/group-and-align/spec.md`, story 7 and "File format" under Implementation Decisions.

- [x] Boards with nested groups round-trip through save and open, and through the autosave.
- [x] A board without groups is written exactly as before.
- [x] Each kind of broken group is dropped on read and counted.
- [x] A golden board with nested groups is checked in: it opens identically and re-saves to the same JSON apart from ids.
- [x] `docs/product-spec.md` section 4 documents the `groups` key.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-30, closing:** `BoardDocument` carries the board's `Grouping`. `BoardFileWriter` writes a top-level `groups`
array after `objs`, only when there are groups: `{ "id": "…", "members": ["…", …] }`. The format version stays 1.
`EditorSession.Snapshot` puts the board's groups in the document, and `Load` gives them to the new
`Board.Reset(objects, grouping, assets)`, which checks them; save, open and the autosave all go through these two.

Objects now keep their ids when a file is opened, since groups name their members by id. Before, every object got a new
id on every load, which the product spec justified by "nothing in the file refers to an object id". An object whose id
is missing, unreadable or already taken by an earlier object gets a new one. The golden tests now compare re-saves with
the reference files exactly, ids included.

Reading `groups` (`GroupEntries`) is lenient. A damaged entry is skipped; a group whose id is an object's, or repeats an
earlier group's, is dropped. A member that is unknown, is the group itself, or already belongs to an earlier group is left
out. A group left with fewer than two free members is dropped and claims none, so a later group can still have them; a
group inside itself is dropped. Every group dropped or skipped is added to `SkippedObjects`, and the "Opened…" notice now
says "damaged object(s) or group(s)".

Tests: `BoardFileGroupTests` (ids kept or renewed, round trip, layout, no key without groups, each lenient case),
`AutosaveStoreTests` (groups restored), `GoldenFileTests` with `Golden/groups.localwhiteboard` (nested groups),
`GroupFileTests` (save and reopen in the session; a click on a reopened member picks the whole group). The quality gate
passes.
