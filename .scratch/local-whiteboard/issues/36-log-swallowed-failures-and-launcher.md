# 36: Logging: every swallowed failure, and the launcher

**What to build:** Every place that catches a failure and carries on writes it to the log from ticket 35. Today these
failures disappear without trace. The launcher logs its steps and failures to the same file.

**Swallowed failures, at Warning** (the app carries on; nothing changes for the person):

| Where | What is dropped today |
|---|---|
| `Editor/Session/AutosaveScheduler.TryWrite` | an autosave write that failed |
| `Editor/Session/AutosaveScheduler.WritesFinishInTimeAsync` | "Don't save" not waiting for a write that ran past 10 s |
| `Editor/Clipboard/ClipboardCommands.Copy` | the clipboard held by another app |
| `Editor/Session/NoticeOnFailure` | every failure it turns into a notice (paste, drop, picture, copy as picture): log the exception, with its stack, at the notice's level (Warning, or Error for an Error notice) |
| `Persistence/AutosaveStore` (restore, back up, discard) | an autosave that could not be read, backed up or deleted |
| `Persistence/DataFolders.EnsureMyWhiteboardsFolder` | falling back to Documents |
| `App/Adapters/SystemClipboard` (flush) | a picture that could not be flushed |
| `App/Platform/SingleInstance` (pipe listener and hand-over) | pipe errors |
| `App/Platform/ShellIdentity` | the AppUserModelID or relaunch properties not set |
| `App/MainWindow.DropAsync` | a drop whose items could not be read |
| `Rendering/Objects/PicturePainter` | a picture that failed to decode and stays a placeholder (once per asset) |

**Not logged, because the catch is how the code works:**
- the reader's per-object and per-value leniency (`BoardFileReader`, `ObjectEntry`, `DataUrl`). Ticket 35's open line
  already logs the skipped count.
- `AtomicFile` cleaning up and rethrowing. The caller logs the failure.

**The launcher:**
- Logs at Debug: the payload id, whether it unpacked or found the build already there, the file-type registration, and
  each old version it removed or kept (and why).
- Logs at Warning each failure it drops today (`FileType`, the `Installer` catches). At Error, the failure `Program`
  shows in a message box.
- Writes to the same `diagnostics.txt`, appending with shared writes, after it has emptied the file as ticket 35
  decides.
- It references no layer, so it works out the data folder itself: `LOCAL_WHITEBOARD_DATA`, else
  `%LOCALAPPDATA%\LocalWhiteboard`. A test pins that this gives the same folder as `DataFolders`.
- It is built with native AOT. Serilog must be configured in code and build with no trimming or AOT warnings. If it
  can't, the launcher writes its lines with a small appender of its own, at the same levels and in the same format, and
  the closing comment says so.

**Blocked by:** 35

**Status:** done

**Reference:** ticket 25 lists the swallowed failures, and ADR 0009 says why each one is caught.

- [x] Each row of the table logs at its level, with the exception, tested through the highest seam available: session
      tests for the Editor, Persistence tests, and launcher tests against a temporary folder.
- [x] Rows in the App and Rendering are checked by hand, as they have no in-process tests, and each stays at complexity
      3 or below. *Partly: see the closing comment. Rendering turned out to be testable; the App's failures were not
      triggered by hand; accepted by the owner before 1.3.0, as a missed log line costs nothing else.*
- [x] By hand: the single-file exe started twice, with a private data folder and `LOCAL_WHITEBOARD_DIAG=1`, gives one log
      with the launcher's lines and the app's lines, and the second start empties it only once the first copy has closed.
- [x] The single-file build (`tools/build-single-exe.ps1`) still produces a native AOT launcher, with no new warnings.
- [x] ADR 0009 says that every caught failure is now logged.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-26, decided by the owner:** the launcher logs too, and failures are kept apart from debug and trace detail by
level (see ticket 35's table).

**2026-11-26, from ticket 35:**
- **Already done:**
  - The `Editor/Session/NoticeOnFailure` row. Every failure it turns into a notice is logged with its exception: at Error
    for an error notice, and at Warning otherwise.
  - The final autosave's failure, logged as an Error.
- **Still to do here:**
  - The plain autosave write that `AutosaveScheduler.TryWrite` drops still logs nothing; it gets a Warning here.
  - The logging seam is in place: `EditorPorts.Logs`, `Session/EditorLog` for the `[LoggerMessage]` lines, and a
    `LogRecorder` fake in the Editor tests.
  - Persistence doesn't reference the logging abstractions yet.
  - The launcher already has `DiagnosticsFile`, which finds and empties the log, and `Installer.AnyCopyRunning`. Its own
    log lines and its Serilog (or its own appender) are still to do, and so is the test that pins `DiagnosticsFile.For`
    against `DataFolders`.
  - The architecture rule names only the App as a Serilog user (`LayerRules._loggingLibraryUsers`); add the launcher
    there if it uses Serilog.

**2026-11-26, closing:** done. The quality gate passes: 0 warnings, 3,367 tests, Editor at 98.4% of lines and 98.0% of
branches, highest CRAP 12.0.

- **Every row logs at Warning, with its exception:**
  - **Editor:** `EditorLog.AutosaveNotWritten`, `DiscardedWithoutWaiting` (with the `TimeoutException`) and
    `CopyNotOnClipboard`. Session tests cover each, and also the Persistence rows reached through the session.
  - **Persistence:** it now references the logging abstractions. `PersistenceLog` holds the autosave not read, not backed
    up and not discarded, and My Whiteboards falling back to Documents. `AutosaveStore` takes an `ILogger` in its
    constructor; `DataFolders.EnsureMyWhiteboardsFolder` takes one as a parameter, because `DataFolders` is made before
    the log is open.
  - **Rendering:** `RenderingLog.PictureNotDecoded`. `BoardRenderer` and `PngPictureRenderer` now take an `ILogger`.
    Rendering does have in-process tests (the Graphics tests), so this row is tested there, not checked by hand.
  - **App:** `AppLogLines` has the clipboard flush, the hand-over, the pipe listener, the shell identity and the drop.
- **App changes:**
  - `WhiteboardApp` opens the log before the hand-over, so a failed hand-over can be logged. A second copy that hands
    over now writes its startup line (with the switch on), and disposes the log before it exits.
  - The pipe listener logs a failure once, until a launch is received again, so a pipe that keeps failing doesn't fill
    the log.
  - `ShellIdentity` now throws on a failed HRESULT from the process's AppUserModelID, the window's property store and
    the commit, so they are logged. A failed single property is still ignored, so it doesn't skip
    the others.
  - Each method stays at complexity 3 or below (`TryForward` 3, `ListenForever` 3).
  - **Not triggered by hand:** each of these failures needs Windows to refuse (the clipboard, the pipe, the shell or a
    drop). They are built, read through, and in the same shape as the tested rows. The box above stays open for that
    reason.
- **The launcher:**
  - It uses Serilog itself (`Serilog`, `Serilog.Sinks.File`), configured in code in `LauncherLog`, in the App's line
    format, with its level switch and shared writes.
  - A native AOT publish showed no trimming or AOT warnings, so it needs no appender of its own.
  - `build-single-exe.ps1` now prints `IL` warnings, which it hid before.
  - It empties the log first, then opens it. `DiagnosticsFile.StartSession` hands back the line to log once the log is
    open: emptied, kept because a copy is running, or not emptied (Warning).
  - Debug lines: the payload id, unpacked or already there, the file-type registration with how many entries changed,
    the app started, and each old version removed or kept because a copy runs from it.
  - Warning lines: the file type not registered, the unpack lock taken over from a launch that stopped, an old version
    that could not be deleted, the old versions not listed, and a running copy that could not be read.
  - `Program`'s failure is logged at Error before its message box.
  - A test pins `DiagnosticsFile.For` against `DataFolders`, so `Launcher.Tests` references Persistence.
  - The architecture rule now lets the launcher use Serilog, and Rendering the abstractions.
- **Checked by hand** with the single-file exe, a private `LOCAL_WHITEBOARD_DATA` and `LOCAL_WHITEBOARD_DIAG=1`:
  - The first start emptied a log holding an old line, then wrote the launcher's lines and the app's startup line.
  - A second start kept the log ("Kept the log, as a copy of the app is running") and added its lines.
  - After the first copy closed, a third start emptied it again.
  - This also removed an unused older build (`bd042780827ab097`) from the real install folder, as every launch does.
- **Known and left as they are:**
  - **The unreadable-copy check at session start logs nowhere.** It runs before the log is open. It is logged when the
    old versions are looked through, if there are any. ADR 0009 records this, with the log not opening.
  - **Some launcher lines have no test:** "kept because a copy is running", "process could not be read", the outer
    "old versions could not be looked through", and `Program`'s Error. Each needs a real running or unreadable
    `LocalWhiteboard.exe`, or a failure the file system won't give on demand.
  - **A picture that fails to decode is logged once per renderer, not once per asset.** So it is logged again after a
    device loss, and on each export or copy as picture.
- **Test support:** `LogRecorder` and `LogEntry` moved to the Domain tests' `Support`, shared by the Persistence, Editor
  and Rendering tests. The Domain tests reference the abstractions, but the Domain itself still doesn't. The launcher
  tests have a `LogCollector` Serilog sink.
- **Docs:** ADR 0009 (every caught failure is logged, and the exceptions), ADR 0010 (the launcher, Rendering and
  Persistence, and its title), the spec's Product Decisions, and `TOOLSET.md`.
- **Review** (standards and spec, in parallel). Fixed:
  - TOOLSET's architecture and launcher-tests sections were out of date;
  - ADR 0010's title still said only the App writes the log;
  - ADR 0009 didn't name the failures that happen before the log is open;
  - the Don't save warning had no exception;
  - a failed shell property skipped the rest;
  - the listener's `lastFailure` was named the same as the hand-over's but held a different type.

  Kept:
  - the launcher's message templates are inline: Serilog has no `[LoggerMessage]`, and CA1848 doesn't apply;
  - `FileType.Register(log, register)` is a test seam;
  - `StartSession` returns `Action<ILogger>`;
  - `SingleInstance` takes its logger per method, because it is made before the log is open.

