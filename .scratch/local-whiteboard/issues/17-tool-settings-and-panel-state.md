# 17: Tool settings and panel state

**What to build:** The properties panel's logic, as data the window only has to apply.

**Tool settings:**
- the shared ink colour, the highlighter's own colour and the note colour;
- the width slider value (1–40), fill, the shape kind, and the style for new text.

**What the controls do:**
- **Main palette**: recolours lines, shapes and text when the Select tool is active (notes and pictures are skipped).
  Otherwise it sets the active tool's colour.
- **Note palette**: sets the new-note colour, and recolours the selected notes.
- **Width slider**: re-sizes the selection. Dragging it is coalesced into one undo step.
- **Fill**: sets fill on the selection or on the next shape.

**The computed panel state:**
- which groups show: colour, note colour, width, fill and text;
- whether the properties panel shows at all, and whether the actions panel shows;
- the checked shape-kind and tool buttons, the fill check, and the undo and redo enabled states;
- the active swatch of each palette. The main palette is dimmed when nothing has a colour.

**Blocked by:** 16

**Status:** done

**Reference:** `docs/product-spec.md` section 2.4.

- [x] The panel state is a pure function of the session state. There is a table-driven test for every tool, and for a
      selection made of each object kind.
- [x] Session tests cover the recolour skip rules, the coalesced slider drag, and fill.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25, from ticket 11:** `EditorSession.PanelStateChanged` is raised when the tool, the board or the
view changes (the zoom label). It has no payload yet; add the computed panel state here.

**2026-11-25, from ticket 12:** `LocalWhiteboard.Editor.Properties.ToolSettings` exists, reached as
`EditorSession.Settings`. It has `InkColor` (#1b1b1b), `HighlighterColor` (#ffe14d), `Width` (4) and
`ColorFor(StrokeTool)`. Its setters are public for now. Route changes through session commands that raise
`PanelStateChanged` (ADR 0004), and add the note colour, fill, shape kind and new-text style here.

**2026-11-25, from ticket 13:** `ToolSettings` now also has `ShapeKind` (Rectangle) and `ShapeFill` (false), with public
setters, read by the Shape tool. Route them through session commands too. The snap toggle's checked state is
`EditorSession.SnapToGrid`.

**2026-11-25, closing:** the panel state is `PanelState` (Editor/Properties). It is computed by `PanelState.Of(session)` and
read as `EditorSession.PanelState`. `PanelStateChanged` now carries it as `PanelStateChangedEventArgs.State`. It holds:
- the checked tool, shape kind and snap toggle;
- the five groups (`ShowsColor`, `ShowsNoteColor`, `ShowsWidth`, `ShowsFill`, `ShowsText`);
- `ShowsProperties` and `ShowsActions`;
- `FillChecked`, `Width` and `TextStyle`;
- `ActiveSwatch`, `PaletteDimmed` and `ActiveNoteSwatch`, as indexes into `Palettes.Main` and `Palettes.Note`;
- `CanUndo`, `CanRedo` and `ZoomPercent`.

The controls call `PanelCommands`, reached as `EditorSession.PanelCommands`:
- `SetColor`, `SetNoteColor`, `SetWidth` (kept to 1–40, with coalesce key `"width"`), `Fill`, `ClearFill` and `SetShapeKind`
  (which also switches to the Shape tool, as a shape button press should).
- The `ToolSettings` setters are now internal, so these commands are the only way to change a setting.
- `ToolSettings` gained `NoteColor`, `NewTextStyle` and `ColorFor(ITool)`.
- Recolouring and resizing go through `SelectionCommands.ReplaceSelected`, which is now internal.

The Text, Note and Image tools don't exist yet, so their panel rules wait for ticket 18; see the comment there. When the
fill box is hidden, `FillChecked` falls back to the next shape's fill; nothing shows a hidden box's state.

Tests:
- `PanelStateTests`: a table for every tool, and one for a selection of each specimen kind.
- `PanelCommandsTests`.

The quality gate passes.
