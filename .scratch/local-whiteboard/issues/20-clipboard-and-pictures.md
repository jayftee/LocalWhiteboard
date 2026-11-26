# 20: Clipboard, pasting and adding pictures

**What to build:**

- **In-app copy, cut and paste**:
  - Ctrl+C keeps the objects and puts the marker text on the system clipboard through the clipboard port.
  - Ctrl+X copies, then deletes.
  - Ctrl+V pastes with a 24-unit offset that grows with each paste, and selects what was pasted.
- **Pasting outside content**, in this order:
  1. a bitmap becomes a picture;
  2. picture files become pictures, each 30 units further down and right;
  3. the marker text pastes the in-app objects;
  4. any other text becomes a new text at the view centre (22 units, the ink colour);
  5. with none of these on the clipboard, the in-app objects are pasted.
- **Adding pictures** (from the Image tool's picker, a drop, or a paste):
  - decoding and shrinking pictures over 2,400 px go through the image-decoder port;
  - a picture the asset store refuses gives its reason;
  - the picture is fitted to at most 500 units, centred on the target, put on the grid when snap is on, and kept inside
    the workspace;
  - it is then selected, and the tool switches to Select.
- **Dropping**: a dropped board file opens it, through the document session (ticket 21) or a pending hook.
- **Copy as picture** (Ctrl+Shift+C): copies the selection, or the whole board, through the picture-renderer port, with
  the picture layout (40-unit margin, 2× when it fits, at most 4,000 px). An empty board gives a notice.
- **Failures** become notices, not exceptions.

**Blocked by:** 16

**Status:** done

**Reference:** `docs/product-spec.md` sections 2.6 and 2.7; the UI driver `Run-CopyPicture.ps1`.

- [x] Picture-layout tests pass.
- [x] Session tests with fake clipboard, decoder and renderer ports cover every paste branch, picture placement,
      refusals, and the copy-as-picture sizes reported by `Run-CopyPicture.ps1`.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25, from ticket 15:** the Picture tool's row (`Image`, `Cross`) is missing from
`Each_tool_has_its_own_cursor_when_the_pointer_is_idle` in `tests/LocalWhiteboard.Editor.Tests/Cursor/CursorRulesTests.cs`.
Add the tool to the test's `_tools` map and add the row. Resizing already treats `PictureObject` as keeping its
proportions on a corner unless Shift is held.

**2026-11-25, from ticket 16:** paste can reuse the internal `SelectionCommands.AddAndSelect`. It refuses anything past the
workspace edge with the edge notice, and it leaves a full board to `Board`'s own notice. The duplicate offset (24) is a
private constant in `SelectionCommands`. Share it with the clipboard when paste needs it.

**2026-11-25, from ticket 18:** add the Image tool's rows when the tool exists. It shows no groups. Add it to `PanelStateTests.Each_tool_shows_its_own_groups_with_nothing_selected`, to
`tests/LocalWhiteboard.Editor.Tests/Support/ToolNames.cs`, and to the cursor test's `_tools` map (cursor: Cross).
Its key is I. Like the Text and Note tools, it acts on release (`Gestures/PlaceGesture.cs` shows the pattern). Pasted
text becomes a `TextObject`: make it with `EditorSession.TextMeasurer`.

**2026-11-25, closing:**

**Ports** (Editor/Ports), new and required in `EditorPorts`:
- `IClipboard`: `SetText`, `SetPictureAsync` (which must flush) and `ReadAsync`. `ReadAsync` returns a `ClipboardContent`
  with every form the clipboard holds: `Picture` (the system's bitmap), `Files` (null when there are no files) and `Text`.
  The session picks between them.
- `IExternalFile` (a path, and its bytes read on demand), for picked, dropped and pasted files. The spec's port list did not
  have it.
- `IImageDecoder.DecodeAsync(bytes, largestSide)`, which shrinks and re-encodes as PNG past the largest side.
- `IPictureRenderer.RenderPngAsync(PictureRequest)`, where the request is the objects, the `PictureLayout` and the assets.
- `IFileDialogs.PickPicturesAsync()`. Ticket 21 adds the board pickers.

**Commands**:
- `EditorSession.Clipboard` (`ClipboardCommands`): `Copy`, `Cut`, `PasteAsync` and `CopyAsPictureAsync`, bound to
  Ctrl+C, Ctrl+X, Ctrl+V and Ctrl+Shift+C.
- `EditorSession.Pictures` (`PictureCommands`): `DropAsync`, plus the adding that the Image tool and paste share.
- The Image tool (`ImageTool`, key I, Cross cursor, no panel groups) acts on release, through the shared `PlaceGesture`.

**Behaviour**, as specified, including:
- the marker `__local_whiteboard_objects__`;
- copying with nothing selected emptying what the app holds;
- blank text pasting nothing;
- files with no picture among them pasting nothing;
- the asset being stored before the board commit.

The paste offset is shared with Duplicate (`SelectionCommands.OffsetCopies`).

**Notices**:
- Status-line messages go out as `Informational`:
  - "Paste failed: …", "Drop failed: …", "Could not open the picture: …" and "Could not add the picture: …";
  - the copy result, and the empty board.
- Banner notices go out as `Warning`: the asset store's refusal, and "Could not copy the picture: …".
- Every failure is caught in one place, `Session/NoticeOnFailure`. ADR 0009 records why, and why the Editor's awaits stay on
  the UI thread. CA2007 is off for the Editor and the tests in `.editorconfig`, with that reason.

**Kept simple on purpose:**
- Placement (fit, centre, snap, clamp) is a private step of `PictureCommands`, tested through the session, rather than a
  separate `PicturePlacement`.
- The paste decision lives in `ClipboardCommands.PasteAsync` rather than a `PastePolicy`.
- Pictures go through `AddAndSelect`. Its past-the-edge check never fires for them, because the frame is clamped first.

**The board-file drop** raises `EditorSession.BoardFileDropped`, the pending hook. That adds a fifth event for the window
until the document session takes it over (ticket 21).

**From the earlier comments**:
- The Image rows are in `ToolNames`, `PanelStateTests` and `CursorRulesTests`.
- Paste reuses `AddAndSelect`, with the shared offset.
- Pasted text is made with `EditorSession.TextMeasurer`.

**Tests**:
- `tests/LocalWhiteboard.Editor.Tests/Clipboard/` (`CopyPasteTests`, `PasteOutsideContentTests`, `CopyAsPictureTests`);
- `tests/LocalWhiteboard.Editor.Tests/Pictures/` (`AddingPicturesTests` and `PictureLayoutTests`);
- fakes for every port in `Support/`.

The layout tests keep their reasons in test names and the class summary, to meet the comment rule. The quality gate
passes.
