# 18: Placing and editing text and notes, and text styles

**What to build:** The text-edit session, with no UI.

- **Placing**: the Text tool places a new text at the slider's text size; with snap on, its top-left goes to the grid.
  The Note tool places a 180×180 note centred on the click; with snap on, its corner goes to the grid. Both act on
  release.
- **Starting an edit**:
  - a double-click with Select;
  - F2 with exactly one text or note selected;
  - a click with the Text or Note tool on the top-most text or note.
- **Committing**: Escape, a press elsewhere, a tool change or a file action commits.
  - An empty new text is discarded; emptying an existing text deletes it.
  - A note is kept even when empty.
  - A style change with no typing still counts as a change. The commit is one undo step.
- **Focus grace**: losing focus within 400 ms of the edit starting is ignored (the time source is injected).
- **What gets drawn**: the object being edited isn't drawn while its edit box is open.
- **Text styles**: Bold, Italic, Underline and the three alignments, from buttons and Ctrl+B/I/U.
  - They apply to the text being edited, else to the selected texts and notes.
  - With the Text or Note tool they also set the style for new text, but not while editing a text that already existed.
  - The buttons show the style of the edited text, else of the first selected, else the style for new text.
- **The edit box's place**: the session tells the window where the edit box goes (world box, font size, padding, wrap
  width, alignment, angle and pivot), so the window only positions a `TextBox`.

**Blocked by:** 17

**Status:** done

**Reference:** `docs/product-spec.md` section 2.5; the UI drivers `Run-EditEntry.ps1`, `Run-TextFormat.ps1` and
`Run-Editing.ps1`.

- [x] Session tests cover every entry path, every commit rule, the focus grace, the style rules, and where the edit box
      goes for upright and rotated texts and notes.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25, from ticket 15:** two cursor items wait for the Text and Note tools.

- **Add the waiting test rows.** `tests/LocalWhiteboard.Editor.Tests/Cursor/CursorRulesTests.cs` leaves out the rows for
  tools that don't exist yet. Add them by adding the tools to the test's `_tools` map:
  - Text (`IBeam`) and Note (`Cross`) in `Each_tool_has_its_own_cursor_when_the_pointer_is_idle`;
  - Text in `Other_tools_ignore_the_selection_and_its_handles`, `While_drawing_or_placing_the_tools_own_cursor_stays`
    and `The_ruler_claims_the_press_first…`.
- **No box while editing.** No selection box should be built while a text is being edited. Add that condition to `Session/CursorSituationBuilder.cs` when the edit session exists.

**2026-11-25, from ticket 16:** commit the edit first in these places:
- Escape is bound to `SelectionCommands.ClearSelection` in `StandardKeys`, so check for an open edit there.
- `EditorSession.Undo()` and `Redo()` need it too, so an undo never skips the edit in progress.

**2026-11-25, from ticket 17:** add the Text and Note tools to the panel rules, as `docs/product-spec.md` section 2.4
says:
- `PanelState.Of`:
  - the Text tool shows colour and width;
  - the Note tool shows note colour;
  - the Text or Note tool, or an open edit, shows the text group;
  - `TextStyle` shows the edited text's style first.
- `ToolSettings.ColorFor(ITool)`: the Text tool draws in the ink colour, so the main palette sets it.
- Add the Text, Note and Image rows to `PanelStateTests.Each_tool_shows_its_own_groups_with_nothing_selected`, and to
  `tests/LocalWhiteboard.Editor.Tests/Support/ToolNames.cs`. Image shows nothing.
- `ToolSettings.NewTextStyle` is in place for the style for new text. The text style commands should set it, and raise
  `PanelStateChanged` through `EditorSession.SettingsChanged()`.

**2026-11-25, closing:** the edit session is `TextEditSession` (Editor/Editing), reached as `EditorSession.TextEdit`.

For the window:
- `EditorSession.EditBoxChanged` carries `EditBoxChangedEventArgs`: the `EditBox` (null when the box closes) and `Opened`.
  On `Opened`, put `Box.Text` in the `TextBox` and focus it. On every change, position it.
- `EditBox` is in board units: `Box` (before turning), `FontSize`, `Padding`, `Wraps`, `Style`, `Angle`, `Pivot` (fractions
  of the box), `TextColor` and `Background`. Its screen-pixel margins are already divided by the zoom, so the window
  only maps the box through the view. It is raised again on a zoom or pan, on typing and on a style change.
- The `TextBox`'s `TextChanged` calls `TextEdit.Type(text)`, and its `LostFocus` calls `TextEdit.FocusLost()`. When that
  returns true (the 400 ms focus grace, on the session's clock), give the box focus back.
- `EditorSession.DoubleClicked(position)` starts an edit with Select.
- Send the `TextBox`'s keys to `EditorSession.KeyDown` too. While an edit is open it takes only Escape (commit) and
  Ctrl+B/I/U, and returns false for every other key, so typing never fires a board shortcut.
- `EditorPorts.TextMeasurer` is a new required port: the measurer new texts are made with.

Rules:
- Entry: double-click with Select, F2 with one text or note selected, and a click with the Text or Note tool on the
  top-most text or note (within 4 screen px). The Text and Note tools act on release, at the press point.
- Commit: a press of any button on the canvas, a tool change, Undo, Redo, Escape, focus loss after the grace, and
  starting another edit. File actions should call `TextEdit.Commit()` (ticket 21).
- `ShownObjects` leaves out the object being edited (`TextEdit.EditedId`). The cursor builds no selection box while editing.
- The style commands are `PanelCommands.ToggleBold`, `ToggleItalic`, `ToggleUnderline` and `AlignText`. Ctrl+B/I/U are
  bound to them. They do nothing when the style group doesn't apply, so a press with only shapes selected adds no undo
  step.

From the earlier comments:
- The cursor rows for Text (IBeam) and Note (Cross) are in `CursorRulesTests`, and `CursorSituationBuilder` skips
  the box while editing.
- Escape is handled by the editing key map, so `ClearSelection` never sees it while an edit is open, and the selection is
  kept. `Undo()` and `Redo()` commit first.
- `PanelState` and `ToolSettings.ColorFor` have the Text and Note rules, with rows in the tool tables and `ToolNames`. The
  Image rows wait for the Image tool in ticket 20; see the comment there.
- T and M pick the Text and Note tools, so that the tools can be reached by key.

The glossary gains **Edit box** and **Focus grace**, which carry the layout and grace reasons.

Tests: `tests/LocalWhiteboard.Editor.Tests/Editing/` (`PlacingTests`, `StartingTests`, `CommitTests`, `EndingTests`,
`TextStyleRulesTests` and `EditBoxTests`). The quality gate passes.
