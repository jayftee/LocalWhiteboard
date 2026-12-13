# 02: Warn when a board was saved by a newer version

**What to build:** Opening a board file whose format version is higher than the app understands shows a warning that
saving it may lose content. The board still opens, with the same lenient reading as today.

**Blocked by:** None (can start immediately).

**Status:** done

**Reference:** `.scratch/connectors/spec.md`, story 22 and "File format".

- [x] A file with a higher version opens and shows the warning.
- [x] A file with an understood version, or none, opens without it.
- [x] A newer autosave restored at launch is warned about too.
- [x] `docs/product-spec.md` section 4 describes the warning.
- [x] Meets the Definition of Done of `.scratch/local-whiteboard/spec.md`.

## Comments

**2026-12-13, closing:** the reader marks a board whose `version` is a number above `BoardFile.NewestVersion` (1) as
`SavedByNewerVersion`, and the session warns after opening it or restoring it. Ticket 04 raises `NewestVersion` to 2.

One addition: until such a board is saved, the session keeps the mark in the autosave, as the autosave-only key
`newerVersion`. Without it, the next launch would restore the board without a warning, and saving it would overwrite the
newer file. For the same reason a newer autosave is restored even when none of its objects could be read. The version
the writer writes is separate from `NewestVersion`. The quality gate passes.
