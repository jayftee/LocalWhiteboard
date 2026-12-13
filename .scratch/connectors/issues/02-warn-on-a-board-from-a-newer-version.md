# 02: Warn when a board was saved by a newer version

**What to build:** Opening a board file whose format version is higher than the app understands shows a warning that
saving it may lose content. The board still opens, with the same lenient reading as today.

**Blocked by:** None (can start immediately).

**Status:** ready-for-agent

**Reference:** `.scratch/connectors/spec.md`, story 22 and "File format".

- [ ] A file with a higher version opens and shows the warning.
- [ ] A file with an understood version, or none, opens without it.
- [ ] A newer autosave restored at launch is warned about too.
- [ ] `docs/product-spec.md` section 4 describes the warning.
- [ ] Meets the Definition of Done of `.scratch/local-whiteboard/spec.md`.
