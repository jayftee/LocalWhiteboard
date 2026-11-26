# 35: Logging: an ILogger seam, Serilog in the App, and one diagnostics file

**What to build:** Logging across the code base, with log levels that separate debug and trace detail from real failures.
It replaces today's frame-timing `Diagnostics` class and adds the open log that ticket 26 left as a follow-up.

**The seam:**
- The Editor and Persistence log through `ILogger` from `Microsoft.Extensions.Logging.Abstractions`, a platform-free
  package. The Domain does not log.
- Only the App references Serilog (`Serilog`, `Serilog.Sinks.File`, `Serilog.Extensions.Logging`), with the package
  versions in `src/Directory.Build.props`. The architecture tests forbid Serilog in every other project except the
  launcher (ticket 36).
- `EditorPorts` gains an optional `Logs` (`ILoggerFactory`), defaulting to `NullLoggerFactory`, so existing tests don't
  change.

**Levels.** The same meaning everywhere:

| Level | Used for | Written |
|---|---|---|
| Verbose | Frame timing (the per-second summaries `Diagnostics` writes today) | only with `LOCAL_WHITEBOARD_DIAG=1` |
| Debug | Timings and counts: open, save, autosave and export, and the launcher's steps (ticket 36) | only with `LOCAL_WHITEBOARD_DIAG=1` |
| Information | One startup line: version, build date, data folder, whether started by the launcher | only with `LOCAL_WHITEBOARD_DIAG=1` |
| Warning | A failure the app recovered from or dropped on purpose (ticket 36) | always |
| Error | A failure the person was told about as an error, or one that lost data (open, save, export, final autosave) | always |

**The file:**
- One file, `diagnostics.txt`, in the data folder (`DataFolders.AutosaveFolder`). `LOCAL_WHITEBOARD_DATA` copies keep
  their own file.
- It holds one session:
  - **Started by the launcher:** the launcher empties the file, but only when no `LocalWhiteboard.exe` from its install
    folder is running. It already checks this before removing old versions (`Installer.IsInUse`). The app never empties
    the file.
  - **Started directly** (`LOCAL_WHITEBOARD_LAUNCHER` unset, as in development and the UI drivers): the app that becomes
    the single instance empties the file.
  - **A second launch**, which hands its board over and exits, never empties the file.
- Every writer appends with shared writes, so the running copy, a second launch and the launcher can all write at once.
- A failure to write the log never reaches the person and never stops the app.

**What this ticket logs:**
- **Open:** file size, object and point counts, skipped-object count, and read and parse time, at Debug. A refused or failed open is an Error, with the reason.
- **Save, Save as, autosave and Export PNG:** bytes written and time taken, at Debug. A failure is an Error.
- **The final autosave's failure** (ticket 29) is an Error, as well as its message box.
- **Frame timing** moves onto the logger at Verbose, and `App/Platform/Diagnostics.cs` is deleted. The per-second
  summary arithmetic moves into Rendering as a pure, tested type, so the App only forwards it.

**Blocked by:** 34

**Status:** done

**Reference:** `App/Platform/Diagnostics.cs` (the frame log); `docs/product-spec.md` section 5 (environment switches);
ticket 26's closing comment ("Known and left as they are").

- [x] An ADR records the choice: Serilog behind `ILogger`, and the level table above.
- [x] Session tests, with a fake logger that records entries, cover each line above at its level: the open, save,
      autosave and export timings with their counts, and every Error.
- [x] Persistence tests cover any Persistence logging this ticket adds.
- [x] An architecture test fails when a project other than the App (and the launcher, after ticket 36) references
      Serilog, or when the Domain references the logging abstractions.
- [x] By hand: with `LOCAL_WHITEBOARD_DIAG` unset, a session with no failures leaves an empty `diagnostics.txt`. With it
      set to 1, opening a board writes the open line, and frame timing appears.
- [x] By hand: a second launch with a board file doesn't empty the running copy's log.
- [x] The spec's Product Decisions have an entry, `docs/product-spec.md` section 5 notes the change, and `TOOLSET.md`
      says where the log is and how to switch on debug logging.
- [x] Every App method stays at complexity 3 or below (the App has no tests).
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-26, decided by the owner:**
- Log with Serilog across the code base, rather than only adding an open line.
- Warnings and errors are always logged; debug and trace detail only with `LOCAL_WHITEBOARD_DIAG=1`.
- One file, overwritten at each launch. The launcher empties it when no copy is running, and the app appends.
- Two tickets: this one (the seam, the file and the timings), and ticket 36 (every swallowed failure, plus the
  launcher).

**2026-11-26, closing:** done. The quality gate passes: 0 warnings, 3,338 tests, Editor at 98.4% of lines and 98.0% of
branches, highest CRAP 12.0.

- **The seam:**
  - The Editor references `Microsoft.Extensions.Logging.Abstractions` 10.0.0, and `EditorPorts.Logs` (an
    `ILoggerFactory`) defaults to `NullLoggerFactory`.
  - The App references Serilog 4.4.0, Serilog.Sinks.File 7.0.0 and Serilog.Extensions.Logging 10.0.0.
  - The versions are in `src/Directory.Build.props`.
  - Persistence logs nothing yet, so it doesn't reference the abstractions. Its checkbox has nothing to cover; ticket 36
    adds its rows.
- **What is logged** (`Session/EditorLog`, as `[LoggerMessage]` methods, because CA1848 asks for them):
  - `Read <file>`: bytes, objects, points, damaged objects left out, and read and parse time. It is logged whether or not
    the board is then opened.
  - `Saved`, `Autosaved` (each write, and the final one) and `Exported`.
  - The Errors: a refused open (by size or by limits), a failed open (with its exception), a failed save and a failed
    export, and the final autosave's failure.
  - Times come from the session's clock, so the tests, which hold it still, read 0 ms.
- **Also done here, ahead of ticket 36:** `NoticeOnFailure` logs every failure it turns into a notice, with the
  exception. It logs at Error when the notice is an error and at Warning otherwise. Save and export fail through it, so
  their Error lines needed it, and splitting it by severity would have been artificial. Ticket 36's row for it is
  therefore done; see the comment there.
- **The App:**
  - `Platform/AppLog` opens Serilog on `diagnostics.txt` with shared writes. The lowest level is Verbose with
    `LOCAL_WHITEBOARD_DIAG=1` and Warning otherwise. When the log can't be opened, the app runs without one.
  - The first copy started without the launcher empties the file.
  - It writes the startup line at Information.
  - `Platform/FrameLog` forwards `Rendering/Scenes/FrameSummary` (pure and tested) at Trace, with the memory figures.
    Frames are timed only when Trace is on.
  - `Platform/Diagnostics.cs` is deleted.
  - `Platform/ThisBuild` gives the About box and the startup line the same version line.
- **The launcher:** `DiagnosticsFile` finds the log (`LOCAL_WHITEBOARD_DATA`, else `%LOCALAPPDATA%\LocalWhiteboard`).
  It empties the log only when `Installer.AnyCopyRunning` finds no app copy running. It never creates the file, and it
  ignores a log it can't empty.
- **Changed from the ticket's wording:** the launcher checks for a running copy under the whole `app` folder, not only
  this build's folder. An older build still running after an update writes to the same log, so emptying it then would
  lose that copy's lines. The cost: a copy running on another `LOCAL_WHITEBOARD_DATA`, or a process that can't be read,
  also stops the emptying, so that session's log keeps the previous session's lines. A copy run from outside the install
  folder, such as a development build, isn't detected.
- **Architecture:** only the App may reference `Serilog*`, the Launcher included until ticket 36, and the Domain may not
  reference `Microsoft.Extensions.Logging*`. Transitive references aren't caught, as with the Windows rule.
- **Checked by hand** against the Debug exe, with a private `LOCAL_WHITEBOARD_DATA`:
  - With `LOCAL_WHITEBOARD_DIAG` unset, a log holding an old line was emptied and stayed empty through a session with
    no failures.
  - With `LOCAL_WHITEBOARD_DIAG=1`, the startup line, `Read strokes.localwhiteboard: 2223 bytes, 5 objects, 13
    points…` and the `Autosaved` lines appeared.
  - A second launch with another board handed it over and exited, without emptying the log. The running copy logged
    the second board's read line and a Verbose frame summary.
  - The launcher's emptying was tested against a temporary folder, not with the single-file exe; ticket 36 runs that.
- **Docs:** ADR 0010, the spec's Product Decisions entry and Ports line, `docs/product-spec.md` section 5, and a
  `TOOLSET.md` section on the log.
- **Review** (standards and spec, in parallel). Fixed:
  - the content-limits refusal had no test;
  - `AutosaveScheduler` logged under `DocumentSession`'s category;
  - two members were public with no outside caller;
  - the new C# files lacked the BOM `.editorconfig` asks for.

  Kept:
  - the timing lines repeat a two-line clock pattern in four places;
  - the "log, then notify" step repeats in three places;
  - the launcher repeats the data-folder rule, because it stands alone (ticket 36 pins it against `DataFolders`);
  - the bool-keyed level map follows `Panels/Shown`, which keeps App methods at complexity 3 or below.

