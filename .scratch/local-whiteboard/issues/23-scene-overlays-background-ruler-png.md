# 23: Scene, overlays, background, ruler drawing, PNG pictures and image decoding

**What to build:** Everything else that draws, plus the Win2D implementations of the Editor's drawing-related ports.

- **One frame**, from a read-only scene snapshot provided by the editor session, drawn in this order:
  1. the background pattern, which thins out by doubling when zoomed out;
  2. the shaded area beyond the workspace edge, and its border;
  3. the objects in view, with the level of detail, skipping the object being edited;
  4. the live stroke and the shape preview;
  5. the ruler, with its ticks, labels and handle;
  6. the selection outlines, the rotation handle and the visible resize handles;
  7. the lasso and the marquee;
  8. the eraser ring.
- **The picture-renderer port**: renders a list of objects to PNG with the picture layout. Pictures are preloaded first.
  It is used by Export PNG and copy as picture.
- **The image-decoder port**: decodes picture bytes, and shrinks anything over 2,400 px to PNG.
- **Diagnostics**: frame timing is recorded when diagnostics are on.

**Blocked by:** 15, 19, 22

**Status:** done

**Reference:** `docs/product-spec.md` sections 2.3, 2.6, 2.8 and 2.9.

- [x] The scene snapshot is defined in the Editor, and Rendering only reads it.
- [x] Offscreen smoke tests pass:
  - [x] the PNG of a known selection has the size `PictureLayout` predicts;
  - [x] the decoder shrinks a 4,000 px picture to 2,400 px.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25, from ticket 12:** the session already exposes what a frame needs from a gesture:
- `EditorSession.ShownObjects` is the board's objects, or the eraser's working copy while erasing;
- `EditorSession.LiveObject` is the stroke being drawn.

Build the scene snapshot from these. The eraser ring (14 screen px at the hover point) is not tracked yet, because the
session does not keep a hover position.

**2026-11-25, from ticket 14:** `EditorSession.Marquee` (a board `Bounds?`) and `EditorSession.LassoLoop` (board
points, or null) give the overlays in progress. A move shows its working copy through `ShownObjects`.


**2026-11-25, from ticket 18:** `ShownObjects` already leaves out the text or note being edited. Draw no handles or
rotation handle while an edit is open. Check `EditorSession.TextEdit.IsOpen` for that.

**2026-11-25, from ticket 19:** draw the ruler from `EditorSession.Ruler`, only when `IsOn`:
- its `Middle` and `Angle`;
- `Ruler.Length` and `Ruler.HalfThickness` for the bar;
- `HandleMiddle` for the rotation handle, drawn 9 screen px in radius.

It is never in a PNG export.

**2026-11-25, from ticket 20:** the PNG renderer implements `IPictureRenderer` (Editor/Ports). It draws
`PictureRequest.Objects` with `PictureRequest.Layout` (translate by the offset, then scale),
on the board colour, with pictures from `PictureRequest.Assets`.

**2026-11-25, from ticket 22:** draw objects with `BoardRenderer.Draw(session, object, zoom, detail)`:
- `detail` comes from `LevelOfDetail.WhileStill` or `WhileMoving` (Editor/Viewing);
- set `DarkBoard` from the board look;
- call `ResetCaches()` when the canvas recreates its resources;
- for the PNG port, await `PreloadPicturesAsync(device, objects)` before drawing, so pictures are not placeholders.

The constructor takes the asset lookup and a redraw callback. The callback is called after a background decode, on the
thread that drew, which should be the UI thread.

**2026-11-25, done:**
- **Scene:** `EditorSession.Scene` returns `Editor/Viewing/Scene`, built by `Session/SceneBuilder`. It holds:
  - the view, the visible area and the board look;
  - the objects in view, the shown count and the level of detail;
  - the selected objects (from the gesture's working copy, so outlines follow a move);
  - `SelectionBox`, whose handles show, set only with Select and no edit open;
  - the live object, the marquee and the lasso loop;
  - `Ruler` as a `RulerPose` (null while off);
  - `EraserRing` as a screen point.
- **Eraser ring:** the session now exposes its hover point internally. With the Eraser tool, a pointer move and the pointer
  leaving the canvas each ask for a redraw. The ring shows only for the Eraser tool, not the pen's eraser end.
- **Rendering:**
  - `Scenes/SceneRenderer` draws the frame in the ticket's order. It takes the `BoardRenderer` and sets `DarkBoard` from
    the look each frame.
  - `BackgroundRenderer`, `OverlayRenderer` and `RulerRenderer` draw the rest.
  - `Drawing/BoardColors` holds the light and dark board colours for the App too.
- **Ports:**
  - `Pictures/PngPictureRenderer` makes its own `BoardRenderer` per call, preloads, draws, and then disposes the bitmaps.
  - `Pictures/Win2DImageDecoder` keeps the original bytes unless a side is over the limit.
- **Diagnostics:** `SceneRenderer` takes an optional `Action<FrameTiming>`. When it is null, nothing is timed. Ticket 26
  wires it to the log, using `LOCAL_WHITEBOARD_DIAG`.
- **For ticket 24:** create one `SceneRenderer` per canvas. Call `Draw(args.DrawingSession, session.Scene)` in
  `CanvasControl.Draw`, and dispose it with the window. Use `BoardColors` for the window background.
- **Complexity:** every new Rendering method is at cyclomatic complexity 3 or below (TOOLSET.md). This is why the ruler's
  ticks are precomputed and the background patterns are a lookup.
- **Glossary:** it now defines **Scene**.
