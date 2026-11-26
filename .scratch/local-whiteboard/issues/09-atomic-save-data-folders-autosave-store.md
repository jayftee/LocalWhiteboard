# 09: Atomic save, data folders and the autosave store

**What to build:**

- **Crash-safe saving**: write to a temporary file in the same folder with write-through, flush it, then rename it over
  the target. On any failure the old file is untouched and no temporary file is left behind.
- **Data folders**:
  - the autosave folder, which `LOCAL_WHITEBOARD_DATA` can override;
  - `Documents\My Whiteboards`, created when first needed, falling back to Documents if it can't be created.
- **The autosave store**: write a board together with its source file and unsaved flag, restore it, back up the previous
  autosave, and discard it.

**Blocked by:** 08

**Status:** done

**Reference:** `docs/product-spec.md` section 2.11.

- [x] Atomic-file tests pass, including the crash test that kills a helper process mid-write.
- [x] The autosave store is tested:
  - [x] a round trip keeps the source file and the unsaved flag;
  - [x] restoring ignores an autosave with an empty board;
  - [x] the backup copies the previous autosave;
  - [x] discarding removes the autosave.
- [x] The data-folder override is tested without touching the real user folders.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25, from ticket 08:** `BoardFileScaleTests` (in `tests/LocalWhiteboard.Persistence.Tests`) saves its
million-point and points-limit boards with a plain `File.Create`. Switch those two tests to `AtomicFile` once it exists. The autosave store can write through `BoardFileWriter.Write` with a
`BoardDocument` whose `SourceFile` and `Unsaved` are set.

**2026-11-25, closing:** done. The code is in `LocalWhiteboard.Persistence`. There are 35 new tests in
`tests/LocalWhiteboard.Persistence.Tests`, the Persistence suite has 247 in all, and the quality gate passes (Persistence
at 99.8% of lines and 94.2% of branches).

- **Shape of the API:**
  - `AtomicFile`: `Write`, `WriteAllText`, `WriteAllBytes` and `WriteAllTextAsync`.
  - `DataFolders` takes the environment-variable lookup and the special-folder lookup in its constructor, so tests never
    touch the real folders. `DataFolders.ForThisUser()` gives the real ones. It has `AutosaveFolder`, `DocumentsFolder`,
    `MyWhiteboardsFolder` and `EnsureMyWhiteboardsFolder()`.
  - `AutosaveStore(folder, reader)` has `Write`, `TryRestore`, `BackUp` and `Discard`, plus `AutosavePath` and
    `PreviousAutosavePath`.
    - `Write(BoardDocument)` takes the board with `SourceFile` and `Unsaved` already set. A `bool` parameter would trip
      CC0041.
    - `TryRestore` returns null for a missing, unreadable or empty autosave. It catches every exception, so a broken
      autosave never stops startup.
    - `BackUp` and `Discard` are best effort, and return whether they succeeded.
- **The crash helper** is `tests/LocalWhiteboard.CrashWriter`, a plain `net10.0` exe. It references Persistence and is
  built by the test project through a `ReferenceOutputAssembly="false"` reference. It has its own
  `Directory.Build.props`, so it gets the analyzers but not the test framework.
- **Tests**, as the analyzers shaped them:
  - reasons in test names, not inline comments (ADR 0005);
  - `ReadAllTextAsync` in the async tests;
  - invariant culture and ordinal comparison in the crash test.
  
  `new Random(7)` is kept behind a CA5394 pragma, as in `GridSnapTests`.
- **`BoardFileScaleTests`** now saves through `AtomicFile`, as ticket 08 asked. The million-point save is still under 1 s
  with write-through.
- **Glossary:** a new entry, **Previous autosave**.
