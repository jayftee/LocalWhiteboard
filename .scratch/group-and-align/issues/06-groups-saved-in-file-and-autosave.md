# 06: Groups are saved in the board file and the autosave

**What to build:** A board's groups are written to and read from the file, so they survive closing, reopening and an
autosave restore.

- A top-level `"groups"` array, written only when the board has groups:
  `"groups": [ { "id": "…", "members": ["<object or group id>", …] } ]`. The format version stays 1.
- Reading is lenient: a member id that is unknown, or already a member of an earlier group, is dropped; a group left
  with fewer than two members, or one that would contain itself, is dropped and counted as a skipped object is.
- The autosave carries groups the same way.

**Blocked by:** 05 (groups on the board).

**Status:** ready-for-agent

**Reference:** `.scratch/group-and-align/spec.md`, story 7 and "File format" under Implementation Decisions.

- [ ] Boards with nested groups round-trip through save and open, and through the autosave.
- [ ] A board without groups is written exactly as before.
- [ ] Each kind of broken group is dropped on read and counted.
- [ ] A golden board with nested groups is checked in: it opens identically and re-saves to the same JSON apart from ids.
- [ ] `docs/product-spec.md` section 4 documents the `groups` key.
- [ ] Meets the spec's Definition of Done.

## Comments
