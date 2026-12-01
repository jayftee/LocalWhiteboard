# 04: Align objects, with the reference outlined

**What to build:** The six align commands for objects, and a way to see the reference.

- With two or more objects selected, the reference is outlined more heavily than the rest of the selection.
- An **Align ▾** menu sits beside the stacking buttons in the actions panel: Align Left, Align Center, Align Right, Align
  Top, Align Middle, Align Bottom. It has no keys.
- With two or more selected, every object but the reference moves so its bounds' edge or middle matches the reference's.
  The reference never moves.
- With one selected, it moves to line up with the upright box around the bounds of every other object on the board.
- Align is greyed out with nothing selected, or with one selected and nothing else on the board.
- Bounds, not frames: a turned object aligns by its upright box as drawn, a thick line by its painted edge.
- Snap is not applied. Each align is one undo step; an align that moves nothing commits nothing.
- An align that would put anything past the workspace edge is refused, as a whole, with Duplicate's warning.

**Blocked by:** 01 (ordered selection and the reference).

**Status:** ready-for-agent

**Reference:** `.scratch/group-and-align/spec.md`, stories 18 and 21–27; glossary "Align", "Reference", "Bounds".

- [ ] Each of the six edges is tested with several objects and with one object.
- [ ] Turned objects and thick lines align by their bounds.
- [ ] The reference does not move; it is outlined more heavily in the scene.
- [ ] Align is greyed out exactly when it cannot act, through the panel state.
- [ ] Snap on does not change the result.
- [ ] One undo step per align; the workspace-edge refusal and its notice.
- [ ] `docs/product-spec.md` describes Align and the reference outline.
- [ ] Meets the spec's Definition of Done.

## Comments
