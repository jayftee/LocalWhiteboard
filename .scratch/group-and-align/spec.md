# Spec: Group and align

**Status:** needs-triage

Background documents: `docs/product-spec.md`, `GLOSSARY.md` (Group, Reference, Align, Selection, Bounds) and ADR 0011.

## Problem Statement

People build diagrams on the board out of several objects: a box with its label, an arrow with its note. Today they can
only act on such a set by selecting it again every time, and nothing keeps it together. Lining objects up is done by eye
or by snap, so edges that should match are often a unit or two apart.

Picking a set is also limited: the marquee, the lasso and select all each replace the selection, so there is no way to
build up a selection a piece at a time, or to take one piece out of it.

## Solution

- **Groups**: several objects or groups joined into one, saved with the board, picked and acted on as one, and taken apart
  again by ungrouping.
- **Building a selection**: Shift+click and Ctrl+click add or take away one object or group; Shift or Ctrl with a marquee
  or lasso adds what it picks. The selection keeps the order things were picked in, and the first one, the reference, is
  drawn differently.
- **Align**: six commands that line the selection up with the reference by left, centre, right, top, middle or bottom.
- **Copy by dragging**: Ctrl+drag on the selection drags copies of it and leaves the originals where they were.
- **Distribute**: two commands that space the selection evenly, horizontally or vertically.

## User Stories

### Groups
1. As a board user, I want Ctrl+Shift+G to join two or more selected objects or groups into a group, so that I can move and
   change them as one.
2. As a board user, I want grouping refused when only one object or group is selected, so that a group always joins
   something.
3. As a board user, I want to group groups, so that I can build a diagram out of parts that are themselves grouped.
4. As a board user, I want Ctrl+Shift+U to ungroup every selected group by one level, leaving its members selected, so
   that I can change one part and group it again.
5. As a board user, I want grouping and ungrouping each to be one undo step, so that I can take either back at once.
6. As a board user, I want grouping and ungrouping never to change what is drawn over what, so that nothing is hidden or
   uncovered by them.
7. As a board user, I want my groups saved in the board file and in the autosave, so that they are still there when I
   open the board again.
8. As a board user, I want a click on any member of a group to select the whole group, so that I can't pull a part out of
   it by accident.
9. As a board user, I want to double-click a text or note inside a group to edit its words, so that I don't have to
   ungroup to fix a typo.
10. As a board user, I want moving, nudging, rotating, resizing and the arrange commands to act on a group as they act on
    several selected objects, so that a group behaves as I already expect.
11. As a board user, I want a group's selection box to be the upright box around all its members, so that I see the space
    it takes on the board.
12. As a board user, I want Delete, Cut and the eraser to remove a whole group, so that I never leave half a diagram
    behind.
13. As a board user, I want Duplicate, Copy and Paste to make a new group of new members, so that a copied part stays
    joined.
14. As a board user, I want a colour, width or style change in the properties panel to apply to every member of a selected
    group, so that I can restyle a part in one go.

### Building a selection
15. As a board user, I want Shift+click or Ctrl+click on an object or group to add it to the selection, or take it out if
    it is already in it, so that I can build a selection a piece at a time.
16. As a board user, I want Shift or Ctrl with a marquee or lasso to add what it picks to the selection, so that I can
    add a whole area at once.
17. As a board user, I want the marquee to pick whatever is inside it or crosses it, with or without Shift and Ctrl, so
    that the two never pick differently.
18. As a board user, I want the first object or group in my selection, the reference, outlined more heavily, so that I
    know what an align will line the others up with.
19. As a board user, I want the backmost thing picked to be the reference when a marquee, lasso or select all picks
    everything at once, so that the reference is predictable.
20. As a board user, I want the next thing in the selection to become the reference when I take the reference out, so that
    there is always one.

### Align
21. As a board user, I want Align Left, Center, Right, Top, Middle and Bottom to line every selected object or group up with
    the reference, by their bounds, so that their edges or middles match exactly.
22. As a board user, I want the reference never to move during an align, so that I choose what stays put by picking it
    first.
23. As a board user, I want a single selected object or group to line up with the box around everything else on the board,
    so that I can put one thing in line with the rest.
24. As a board user, I want Align greyed out when there is nothing to line up with, so that I don't press a button that
    can do nothing.
25. As a board user, I want an align to be exact even with snap on, and one undo step, so that I get exactly what I asked
    for and can take it back at once.
26. As a board user, I want an align refused with a warning when it would push anything past the workspace edge, so that
    nothing is lost off the board.
27. As a board user, I want Group, Ungroup and an Align menu beside the stacking buttons in the actions panel, so that I
    find them with the other selection commands.

### Copy by dragging
28. As a board user, I want Ctrl+drag on the selection to drag copies of it and leave the originals in place, so that I can
    copy something to exactly where I want it.
29. As a board user, I want a copy-drag to be one undo step, to select the copies, to stop at the workspace edge as a move
    does, and to be refused like Duplicate on a full board, so that it behaves as moving and duplicating do.

### Distribute
30. As a board user, I want Distribute Horizontally and Distribute Vertically to make the gaps between the bounds of the
    selected objects and groups equal, so that they are evenly spaced even when their sizes differ.
31. As a board user, I want the two outermost along that direction to stay where they are, whatever order I picked things
    in, so that I set the space to be shared by placing the ends.
32. As a board user, I want neighbours to overlap by equal amounts when there is not room for them all, so that the
    result is still even.
33. As a board user, I want Distribute greyed out with fewer than three objects or groups selected, so that I don't press
    a button that can do nothing.
34. As a board user, I want a group to be spaced as one item, so that its parts stay together.
35. As a board user, I want a distribute to be exact even with snap on, one undo step, and refused with a warning at the
    workspace edge, so that it behaves as Align does.
36. As a board user, I want a Distribute menu beside the Align menu, so that I find the two together.
37. As a board user, I want distributing never to change what is drawn over what, so that nothing is hidden or uncovered
    by a change of stacking order.

## Implementation Decisions

- **Domain: groups are part of the board.**
  - A group has an id and an ordered list of member ids; a member is an object or another group. It has no geometry, angle
    or place in the stacking order of its own (ADR 0011).
  - The board holds its groups beside its objects, and a snapshot holds both, so undo and redo restore groups.
  - Invariants, checked on every commit: a group has at least two members; every member exists; an object or group is a
    member of at most one group; no group contains itself, directly or not.
  - The **outermost** item of an object is the group at the top of its chain of groups, or the object itself when it is in
    no group. Selection, hit-testing, erasing and copying work on outermost items.
  - A group's bounds are the upright box around its members' bounds. Its place, where one is needed (ordering what a
    marquee picks), is that of its backmost member.
- **Selection** (`SelectionSet`) holds outermost items (object ids and group ids) in the order they were picked, without
  duplicates, and that order survives removals. The reference is its first item. Code that needs objects expands groups
  into their member objects. When an object or group disappears from the board, it leaves the selection and the next item
  becomes the reference.
- **Key map**: Ctrl+Shift+G groups, Ctrl+Shift+U ungroups. Binding Ctrl+Shift+U ends its fall-through to Ctrl+U
  (underline). G and Shift+G still toggle snap.
- **Pointer, with the Select tool**:
  - Shift+ or Ctrl+press on an unselected item adds it at once, so a drag that follows moves or copies it with the rest.
    Shift+ or Ctrl+press on a selected item takes it out on release, if the pointer did not move.
  - Shift+ or Ctrl+press on empty board starts a marquee that adds what it picks after what is already selected, backmost
    first. With the Lasso tool, Shift or Ctrl adds in the same way.
  - Ctrl+drag that starts on an item copy-drags the selection: the copies follow the pointer, with snap as a move has it,
    and the originals stay. On release the copies are added in front of everything, keeping their order, as Duplicate adds
    them, and are selected. The copies stop at the workspace edge as a move does. Whether a drag copies is decided at the press. A Ctrl+press released without moving is a
    Ctrl+click.
  - Handle drags (resize, rotate) keep their own Shift meaning.
- **Commands** (`SelectionCommands`, reached by keys and buttons alike):
  - `Group`: refused with fewer than two selected items. The new group's members are the selected items, in stacking
    order, and the group becomes the only selected item.
  - `Ungroup`: replaces each selected group by its members, which stay selected in its place, in stacking order. Selected
    objects that aren't groups stay selected. Does nothing when no group is selected.
  - `Align(edge)` with six edges. With two or more items, every item except the reference moves so that its bounds' edge
    or middle matches the reference's. With one item, the target is the upright box around the bounds of every other
    outermost item on the board. A group moves its members all by the same offset. Snap is not applied. A move past the
    workspace edge refuses the whole align with Duplicate's warning. An align that moves nothing commits nothing.
  - Delete, Cut, Copy, Paste, Duplicate and copy-drag carry groups: removing an item removes its members, and copying an
    item copies its members and its groups with new ids.
  - The eraser removes the outermost item of every object its ring touches.
  - The arrange commands, rotation, resizing, nudging and the properties panel act on the member objects of the selected
    items, exactly as on several selected objects.
  - `Distribute(direction)`, horizontal or vertical: refused with fewer than three selected items. Along the direction,
    the first end is the item whose bounds start lowest and the last end is, of the others, the one whose bounds end
    highest; a tie goes to the backmost for the first and the frontmost for the last. Both stay. The rest are ordered by
    the middles of their bounds (a tie puts the backmost first) and moved along that direction only, so that all gaps are
    equal; the gap is negative when they don't fit. A group moves its members all by the same offset. The stacking
    order does not change. Snap is not applied. A move past the workspace edge refuses the whole distribute with Duplicate's warning. A distribute that
    moves nothing commits nothing.
- **Scene**: the reference is outlined more heavily than the rest of the selection when two or more items are selected.
  Each selected group is outlined by its bounds.
- **Panel state**: Group, Ungroup and an **Align ▾** menu (Align Left, Align Center, Align Right, Align Top, Align Middle,
  Align Bottom) sit beside the stacking buttons. Group is enabled with two or more selected items, Ungroup with at least
  one selected group, Align with two or more selected items, or with one when the board holds another outermost item.
  The tooltips name the keys.
  A **Distribute ▾** menu (Distribute Horizontally, Distribute Vertically) sits beside Align, enabled with three or
  more selected items.
- **File format** (`docs/product-spec.md` section 4): a top-level `"groups"` array, written only when the board has groups:
  `"groups": [ { "id": "…", "members": ["<object or group id>", …] } ]`. The version stays 1, since a reader that skips the
  key still gets every object. Reading is lenient: a member id that is unknown, or already a member of an earlier group,
  is dropped; a group left with fewer than two members, or one that would contain itself, is dropped and counted as a
  skipped object is. The autosave carries groups the same way.
- **Docs**: `docs/product-spec.md` gains groups, the selection rules, align and copy-drag in section 2.3, the keys in
  section 2.14, and the `groups` key in section 4. Its loose use of "a group" for several selected objects is reworded to
  "several objects".

## Testing Decisions

- The seams are those of the main spec: the **Editor session façade** first, driven by pointer and key input with fake
  ports; then the **Domain** API (groups, invariants, align maths, outermost items); then **Persistence** (writing and
  reading `groups`, lenient reading of broken groups); then the **UI-driver** scripts.
- Session tests cover every command through the key map and directly as a button calls it, including each refusal and
  its notice, and each undo and redo.
- Align is tested for all six edges, with turned objects and thick lines (bounds, not frames), with a group as reference
  and as a moved item, with one selected item, and at the workspace edge.
- Selection order is tested across adds, removals and re-adds, so that the reference is right after a removal.
- A golden board with nested groups is checked in: it must open identically, and re-saving it must give the same JSON
  apart from ids.
- The quality gate and the **Definition of Done for every ticket** of the main spec (`.scratch/local-whiteboard/spec.md`)
  apply to every ticket here.

## Out of Scope

- Picking or changing one member inside a group without ungrouping, other than editing a text's or note's words.
- Adding a member to a group or taking one out.
- A group with its own angle, text or style.
- Spacing by a typed amount, and keys for the align and distribute commands.
- Connectors that stay attached to objects.
