# 11: Copies stay joined

**What to build:** Duplicate, Copy and Paste, and Ctrl+drag keep a copied diagram joined. When both a line and the object
at one of its ends are copied, the copy of the line attaches to the copy of the object. Otherwise that end of the copy is
free, and the originals are unchanged.

**Blocked by:** 08 (draw onto an anchor and follow).

**Status:** ready-for-agent

**Reference:** `.scratch/connectors/spec.md`, story 19; "The rest of the app".

- [ ] Each of the three ways of copying joins the copies, for groups too.
- [ ] A line copied without its object has that end free.
- [ ] An object copied without its line gains no line.
- [ ] Meets the Definition of Done of `.scratch/local-whiteboard/spec.md`.
