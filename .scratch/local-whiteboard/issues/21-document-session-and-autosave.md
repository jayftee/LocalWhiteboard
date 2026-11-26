# 21: Document session: new, open, save, export, autosave, restore and close

**What to build:** The file and session flows, testable with fake ports.

- **Unsaved state**: the dirty flag (set by board, look and snap changes) and the title (`• <name> — Local Whiteboard`,
  with "Untitled" when there is no file). "Unsaved work" means dirty and not empty.
- **New and Open** ask "Discard and …" when there is unsaved work.
- **Opening a file**:
  - files over 400 MB, or over any board limit, are refused with an explanation;
  - reading and parsing run off the caller's thread;
  - damaged objects are counted in the status message;
  - the view, background, dark and snap settings are restored.
- **Save and Save as**:
  - the picker suggests a folder next to the current file, else `My Whiteboards`;
  - the write runs on a worker thread, from an immutable snapshot;
  - a cancelled picker means not saved.
- **Export PNG** at most 8,000 px on a side, through the picture-renderer port.
- **Background, dark board and snap** are part of the board's look, so changing them marks the board dirty.
- **Autosave**:
  - it is written 900 ms after the last change (the scheduler is injected), one write at a time, through the autosave
    store;
  - it is restored on launch, carrying on with the source file and the unsaved state;
  - a board named on the command line backs up the autosave and opens instead.
- **Closing**: the window asks Save / Don't save / Cancel. "Don't save" discards the autosave and stops any further
  autosaving. A final autosave runs on exit.
- **Messages**: every status message, error and notice goes through the notifier port.

**Blocked by:** 09, 11

**Status:** done

**Reference:** `docs/product-spec.md` section 2.11.

- [x] Session tests drive every flow with fake dialogs, pickers, scheduler and notifier, including:
  - [x] cancelling at each prompt;
  - [x] refusals on open;
  - [x] restoring with and without a source file that still exists;
  - [x] "Don't save" leaving no autosave behind.
- [x] The final autosave waits up to 10 s for a write already running, then writes anyway. Ticket 29 revisits this.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25, from ticket 09:** `AutosaveStore` and `DataFolders` are in `LocalWhiteboard.Persistence`. This ticket still
has to carry the following rules:

- **Writing never interrupts the user.** `AutosaveStore.Write` throws on failure. The scheduler must swallow the
  failure.
- **Restoring an autosave**:
  - the store gives back the board, `SourceFile` and `Unsaved`;
  - this ticket decides that the current file is `SourceFile` only if that file still exists;
  - and that the board is dirty when there is no file or when `Unsaved ?? true`.
- **Where Open starts**: next to the current file; otherwise My Whiteboards if it exists,
  without creating it; otherwise Documents.
- **Where Save starts**: next to the current file; otherwise
  `DataFolders.EnsureMyWhiteboardsFolder()`.
- **Discarding:** wait for an in-flight write before deleting the autosave, so the write can't bring it back.

**2026-11-25, from ticket 13:** snap lives on `EditorSession.SnapToGrid`, changed only by `ToggleSnap()` (G), which
raises `PanelStateChanged`. It is not yet saved with the board or marking it dirty. Wire it to `BoardLook.Snap` here,
both when it changes and when a board is loaded. Loading will need a way to set it, other than a bool-parameter setter
(CleanCoders CC0041).

**2026-11-25, from ticket 18:** every file action must call `EditorSession.TextEdit.Commit()` first, so that text still being typed counts as a change.

**2026-11-25, from ticket 20:**
- A dropped board file raises `EditorSession.BoardFileDropped` (its path). Replace that event with opening the file through
  the document session, and drop the event, so that the window is back to the four events of ADR 0004.
- `IFileDialogs` (Editor/Ports) exists with `PickPicturesAsync`. Add the board open and save pickers to it.
- Export PNG uses `IPictureRenderer.RenderPngAsync` with `PictureLayout.Of(box, 8000)`.
- Failures go through `NoticeOnFailure.RunAsync` (ADR 0009).
- `PictureRequest` will need the dark-board flag once the look lives in the session; copy as picture should pass it too.

**2026-11-25, closing:**

**Where it lives**: `Session/DocumentSession` (exposed as `EditorSession.Document`), `Session/AutosaveScheduler`,
`Session/OpenRefusal` and `Session/Backgrounds`.

**Ports**:
- **`IDialogs`** (new):
  - `ConfirmAsync(Question, actionText)` asks "Discard and …".
  - `AskBeforeClosingAsync(Question)` returns `CloseAnswer` (Save, DontSave or Cancel). The App returns Cancel when the
    dialog can't be shown, so the window stays open while another dialog is up.
- **`IFileDialogs`** gains:
  - `PickBoardToOpenAsync(folder)`;
  - `PickSaveFileAsync(SaveFileChoice)`, which takes the folder, the suggested name, the extension and the description.
- **`EditorPorts`** gains:
  - `Dialogs`;
  - `Worker`, a `TaskScheduler` (the App passes `TaskScheduler.Default`);
  - `Folders`, a `DataFolders`.
- **`PictureRequest.DarkBoard`**: copy as picture and Export both pass it.

**The flows**:
- `StartAsync(boardToOpen)` covers launch.
- `NewAsync`, `OpenAsync`, `OpenFileAsync(path)`, `SaveAsync`, `SaveAsAsync` and `ExportPngAsync` are the file actions.
- `CanCloseWithoutAsking()`, `AskBeforeClosingAsync()` and `AutosaveBeforeExit()` cover closing.
- Ctrl+N, Ctrl+O, Ctrl+S and Ctrl+Shift+S are bound to these flows.
- A dropped board file now opens through `OpenFileAsync`. `BoardFileDropped` is gone, so the window is back to the four
  events of ADR 0004.
- Every flow commits the text edit first.
- Failures become Error notices through `NoticeOnFailure`. Status texts are Informational notices.

**The look**:
- `EditorSession.Look` (a `BoardLook`) holds the look. `SnapToGrid` reads it.
- `ToggleSnap`, `ToggleDark` and `SetBackground` change it and mark the board dirty.
- Loading sets it through the internal `Load(BoardDocument)`, with no bool setter.
- `PanelState` gains `Title`, `DarkChecked` and `Background`. The title therefore reaches the window through
  `PanelStateChanged`.

**Autosave**:
- It runs on `TimeProvider.CreateTimer`. The App's TimeProvider must fire this timer on the UI thread (ADR 0008), because
  the timer takes the snapshot.
- Writes are chained with `ContinueWith` on the worker, so they never need the UI thread. The blocking exit wait
  therefore can't deadlock.
- The exit wait is a real-time `Task.Wait(10 s)`. Its test is in the `Slow` category and takes 10 s.
- "Don't save" waits for a write still running with `WaitAsync(10 s, clock)`, which doesn't block.
- ADR 0009 now names the autosave as the second place that catches every exception.

**Tests**: `tests/LocalWhiteboard.Editor.Tests/Files/`, 74 tests. `FakeWorker` runs work at once, or holds it to test
in-flight cases. `TestFolders` gives each harness a private data folder and Documents folder. The refusals on Open are
tested for 400 MB and for the object count. The points and picture-bytes limits share the same message code and are not
tested, because the files would be very large.

**Found along the way**: Crap4DotNet scores `async` methods at 0% coverage, as it already did iterators. Async methods
therefore stay at complexity 3 or below, which is noted in `TOOLSET.md`.

**Review** (standards and spec, in parallel). Fixed:
- the ADR 0009 wording;
- "backs up" changed to "previous autosave";
- the load and snapshot moved onto `EditorSession` (Feature Envy);
- test-support names.

Kept: "pieces" in the limit refusal, the plainer word for the person (ticket 06).

**Gate**: passed. Editor coverage is 98.1% of lines and 98.2% of branches, and the highest CRAP score is 12.
