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

**Status:** done

**Reference:** `.scratch/group-and-align/spec.md`, stories 18 and 21–27; glossary "Align", "Reference", "Bounds".

- [x] Each of the six edges is tested with several objects and with one object.
- [x] Turned objects and thick lines align by their bounds.
- [x] The reference does not move; it is outlined more heavily in the scene.
- [x] Align is greyed out exactly when it cannot act, through the panel state.
- [x] Snap on does not change the result.
- [x] One undo step per align; the workspace-edge refusal and its notice.
- [x] `docs/product-spec.md` describes Align and the reference outline.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-30, closing:** the Domain has `AlignEdge` (Left, Center, Right, Top, Middle, Bottom) and `Alignment`: how far a
box moves to line up with a target (`ShiftFor`), and an object moved so its bounds line up (`Aligned`).
`SelectionCommands.Align(edge)` plans the align: with several selected, the reference (`SelectionSet.ReferenceId`, the
first picked) is the target and the rest move; with one selected, the target is the upright box around every other object
on the board. Objects already in line are left out; if nothing moves nothing is committed; a move past the workspace edge
refuses the whole align with Duplicate's warning; otherwise one undo step. Snap is not applied.

`PanelState.CanAlign` greys the Align menu out when there is nothing to line up with (one object alone on the board); the
actions panel is hidden anyway with nothing selected. `Scene.Reference` names the reference when several are selected, and
the overlay outlines it solid at 3 px, the others dashed at 1 px. In the App, an Align button with a six-item menu sits
after the stacking buttons; its icon dims when it is disabled. It works under Lasso as under Select.

Not changed from the review: `AlignEdge` keeps its name though two of its values are middles, not edges; the six menu
handlers stay one per item, as the panel's other buttons are.

Tests: `AlignmentTests` (Domain), `AlignCommandTests` (session), `SceneRendererTests` (the heavier outline). The quality
gate passes.
