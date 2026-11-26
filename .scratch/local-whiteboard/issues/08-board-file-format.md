# 08: Board file format: a streaming writer and a lenient reader

**What to build:** Saving and opening `.localwhiteboard` boards, in the format of `docs/product-spec.md` section 4. The
writer and the reader are separate modules, and opening a file gives a board document record.

The **writer** streams the file:
- it flushes every 64 KB and after each picture;
- it writes each pen point on its own line;
- it writes only the pictures that are on the board;
- it writes optional keys only when they differ from the default;
- it writes NaN and infinity as 0;
- it sniffs each picture's MIME type from its magic bytes.

The **reader** reads one object at a time and is lenient:
- it skips unknown keys;
- it skips damaged objects and counts them;
- it clamps the view scale;
- it refuses a file whose `format` is wrong.

**Blocked by:** 06

**Status:** done

**Reference:** `docs/product-spec.md` section 4.

- [x] File tests pass: a round trip for every kind, angles to 4 decimals, and the scale tests (including 1
      million points in well under a second).
- [x] **Golden files**: at least one reference board per object kind is checked in as test data. Each
      opens to the expected objects and re-saves to identical JSON apart from the ids.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25, from ticket 05:**
- The "in the file" cases of `TextWrapTests` and `TextStyleTests` are still to write here: wrap width saved as
  `w` and read back (with the unreadable-width cases), unwrapped text written with no `w`, a note's `w` not confused
  with a text's, every style combination round-tripping for text and notes, only "on" style flags written, hand-written
  style keys, and bold text still bold-wide after reopening.
- Names in the Domain: `PictureObject` and `TextStyle` (glossary). The file uses the `"image"` type and keys. Notes and pictures expose `Frame` instead of `X`/`Y`/`W`/`H`.
- Text needs an `ITextMeasurer` to be built, so the reader must be given one.

**2026-11-25, from ticket 07:** the "the setting in the file" cases of `GridSnapTests` are still to write here:
snap on saved as `"snap": true` and read back without disturbing background and dark board; snap off not written at all,
and a file without it opening with snap off; a hand-written `snap` counting only when it is `true`; the streamed and
text forms agreeing; and the autosave's session details and snap not disturbing each other. `GridSnap` itself is in
`LocalWhiteboard.Domain.Snapping`.

**2026-11-25, closing:** done. The code is in `LocalWhiteboard.Persistence`. The tests are in
`tests/LocalWhiteboard.Persistence.Tests`, 212 of them, and the quality gate passes.

- **Shape of the API:**
  - `BoardFileWriter` is a static class with `Write(Stream, BoardDocument)` and `ToText(BoardDocument)`.
  - `BoardFileReader` takes an `ITextMeasurer` in its constructor. It has `Read(string)` and `Read(ReadOnlyMemory<byte>)`.
  - Both use `BoardDocument`: objects, assets, `View` (`BoardView`: `PanX`, `PanY`, `Scale`), `Look` (`BoardLook`:
    `Background`, `Dark`, `Snap`), `SourceFile`, `Unsaved` and `SkippedObjects`.
  - `BoardFile` holds the format name, the extension and `IsBoardFile`.
- **The reader doesn't build a `JsonDocument` per object.**
  - `ObjectEntry` reads each object's keys in one forward pass and parses pen points straight off the reader.
  - Opening a million points went from 0.80 s, with a `JsonDocument` per object, to about 0.36 s in Debug.
  - The leniency is tested: unknown keys, damaged points, bad colours (including `#-1-1-1`), and text that isn't valid
    UTF-8 (the object is skipped).
- **Golden files:** `tests/LocalWhiteboard.Persistence.Tests/Golden` has five boards (strokes, shapes, texts, notes,
  pictures).
  - Each was hand-written and then saved again with Ctrl+S, so the bytes are the writer's own.
  - They're kept with CRLF (`*.localwhiteboard -text` in `.gitattributes`).
  - The pictures board was written with a JPEG labelled `image/png` and an unused picture. The save corrected the first
    and dropped the second.
- **Edge cases:**
  - An `image` entry with no `aid` is skipped and counted, as the Domain's `PictureObject` refuses a null asset id.
  - If a stroke has two `pts` keys, the last one counts, as with `JsonElement`.
- **Test support:**
  - `Persistence.Tests` references `Domain.Tests` for `Specimens`, `TestColors`, `FakeTextMeasurer` and `Near`, through
    `InternalsVisibleTo`, instead of copying them.
  - Colour parsing is already covered by the Domain's `RgbTests`.
- **Names:**
  - test names say "rotated", not "turned", because the glossary avoids "turn".
  - Bool theory parameters became `TextStyle` data, or split into separate facts (CC0041).
- **For ticket 09:** the scale tests write with a `FileStream`. Once `AtomicFile` exists, switch them to it.

**2026-11-26, after ticket 27:**
- The one-million-point save and open limit is now 2 s each, up from 1 s, as the owner agreed. Under coverage, with the
  launcher tests running alongside, the save took 1.09 s in 2 of 6 gate runs. Alone it takes well under a second.
