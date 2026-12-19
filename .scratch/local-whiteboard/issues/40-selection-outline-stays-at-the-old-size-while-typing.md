# 40: The selection outline stays at the old size while typing into a text

**What to build:** While an existing text is being edited, no dashed outline is left behind at the size the text had
before editing. The edit box already shows how far the text reaches.

**Steps to see it:**

1. With the Select tool, select a text.
2. Double-click it to edit it.
3. Type more words at the end.

The edit box grows with the words. The dashed selection outline stays around the old words only, and cuts across the
new ones. It was seen on a turned text. It goes right when the edit ends, and what is saved is not affected.

**Cause:** the board gets the new words only when the edit is committed. `SceneBuilder` takes `SelectedObjects` from the
board, so the outline is drawn from the old text. `Scene.Objects` already leaves the edited object out
(`EditorSession.ShownObjects`), but `SelectedObjects` does not.

**Proposed fix, to confirm at triage:** the object being edited gets no selection outline. The other choice is an
outline that follows the words as they are typed. That draws a second frame around what the edit box already frames.

**Also to check:** `Scene.SelectedGroupBounds` is worked out from the same list. A selected group with the edited text in
it must not keep the old size either.

**Blocked by:** none.

**Status:** done

- [x] A session test: while an existing text is being edited, the scene has no outline at its old size.
- [x] The same for a turned text.
- [x] Other selected objects keep their outlines.
- [x] The outline of a selected group that holds the edited text is right during the edit.
- [x] After the edit is committed, the outline is back, at the new size.
- [x] `docs/product-spec.md` says what is outlined while a text is edited.
- [x] The quality gate passes.

## Comments

**2026-12-13:** built as proposed: the text or note being edited has no selection outline. A selected group that holds it
is outlined around its other members and the words as typed, and the canvas is redrawn on typing and on a style change.
Covered by `SceneTests`; the quality gate passes. Not tried by hand in the running app.

Later the same day every UI driver was run on the final code, with no failures. The `Run-Editing.ps1` screenshot of a
turned text being typed into shows no outline at its old size. No driver edits a text inside a selected group, so that
case is checked only by `SceneTests`.
