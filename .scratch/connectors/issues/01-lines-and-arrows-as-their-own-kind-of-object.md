# 01: Make lines and arrows their own kind of object

**What to build:** A refactoring that makes room for multi-lines, with no change in what a person sees or does.

- What is particular to lines and arrows (ends, direction, staying thin, head, hit-testing) moves out of the general shape
  code, so that a path of several segments has somewhere to go.
- The point that stays put during a resize is called the **opposite shape handle** in the code, the glossary and the
  product spec. A handle on a selection box is a **shape handle**. This leaves "anchor" free for its meaning in the spec.

**Blocked by:** None (can start immediately).

**Status:** ready-for-agent

**Reference:** `.scratch/connectors/spec.md`, "Terms" and "Docs"; ADR 0007.

- [ ] All existing tests pass with no change to what they assert.
- [ ] Line and arrow behaviour lives in one place, apart from the closed shapes.
- [ ] `GLOSSARY.md` has "Shape handle", and no longer defines "Anchor" as the point that stays put.
- [ ] `docs/product-spec.md` says "opposite shape handle" where it said "anchor".
- [ ] Board files written before and after are identical.
- [ ] Meets the Definition of Done of `.scratch/local-whiteboard/spec.md`.
