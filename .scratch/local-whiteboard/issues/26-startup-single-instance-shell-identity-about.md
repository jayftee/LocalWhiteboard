# 26: Startup, single instance, shell identity, diagnostics and About

**What to build:** Everything about how the app starts and identifies itself.

- **Startup**:
  - the first command-line argument that is an existing board file opens that board (after backing up the autosave);
    otherwise the last autosave is restored;
  - a second launch hands its file to the running copy and exits; the running copy restores and activates its window and
    opens the file.
- **Single instance**: a mutex and a named pipe, scoped to the data folder.
- **Shell identity**: the AppUserModelID `jayftee.LocalWhiteboard`, and the relaunch command when started through the
  launcher.
- **Diagnostics**: logging is switched on by `LOCAL_WHITEBOARD_DIAG=1` and writes to the data folder. It does not
  depend on the window class.
- **The About box** (F1 or the toolbar button) is a XAML user control. It shows the icon, the name, the author, the
  link, the version, the build date and the local-only note. F1 never opens a second one.

**Blocked by:** 25

**Status:** done

**Reference:** `docs/product-spec.md` sections 2.11 and 2.13.

- [x] The pure parts are unit-tested in a platform-free project: picking the board argument, building the version and
      build-date text, and building the pipe and mutex names.
- [x] By hand: a second launch with a board file brings the first window forward and opens the file, and two copies with
      different data folders run side by side.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25, from ticket 24:**
- **The board to open:** `MainWindow(string? boardToOpen)` passes it to `Document.StartAsync`. `WhiteboardApp` still
  creates the window with none. It should take the first command-line argument that is a board file and exists.
- **About:** the About button in `Panels/TopBar.xaml` has no click handler yet, and F1 is not routed. Handle F1 at the
  root, before the check that lets the slider and the edit box keep their keys, so it works everywhere. Then focus the
  canvas.

**2026-11-25, from ticket 25:** show the About dialog through `App/Adapters/Dialogs`. Its guard lets only one
`ContentDialog` open at a time, and a dialog shown outside it would make the next `ShowAsync` throw.

**2026-11-25, closing:**
- **Where things went:**
  - The pure parts are in `Editor/Startup`, tested in `LocalWhiteboard.Editor.Tests/Startup`:
    - `LaunchArguments.BoardToOpen` returns the first existing board file argument, as a full path;
    - `InstanceNames.For` gives the mutex and pipe names for a data folder;
    - `AboutText` holds the About box's text and builds the version and build-date line.
  - They went into the Editor so they could be tested without the platform.
  - The WinUI parts are in `App/Platform` (`SingleInstance`, `ShellIdentity`, `Diagnostics`) and `App/About/AboutDialog`
    (a XAML user control). The About box is shown through `Dialogs.ShowAboutAsync`, so its one-dialog guard also stops
    F1 from opening a second one.
- **Startup:** `WhiteboardApp` picks the board and takes the single-instance place for `DataFolders.AutosaveFolder`. A
  later copy hands its board over and exits. `MainWindow(DataFolders, string?)` now takes the folders from the app.
  `BringToFront` restores a minimised window, activates it, and opens the handed-over board if it exists.
- **Instance names:** the mutex and pipe names come from the SHA-256 of the lower-cased folder, so two spellings of one
  data folder count as the same app and never share an autosave.
- **Diagnostics:** `LOCAL_WHITEBOARD_DIAG=1` turns on frame timing, through `SceneRenderer`'s `recordFrame`. It writes
  `diagnostics.txt` to the data folder. The window no longer owns the folder.
- **Shell identity:** the AppUserModelID is set on the process and on the window, plus the relaunch command when
  `LOCAL_WHITEBOARD_LAUNCHER` names an existing exe. Failures are ignored, as the identity is cosmetic.
- **Checked for real**, against the built exe with private data folders:
  - a second launch with a board file exits in about 200 ms, and the first window opens the file;
  - a minimised first window is restored and brought to the front;
  - two copies with different data folders run side by side;
  - F1 pressed twice shows one About box, with the icon, the name, the author, the link, "Version 1.0.0 · built 25
    November 2026" and the local-only note;
  - the diagnostics log is written.
- **After the code review:**
  - The listener and the shell identity now ignore every failure. A pipe error can no longer end the app.
  - The pipe uses one encoding at both ends.
  - Members used only inside their class are now private, and a few things were renamed.
- **Known and left as they are:**
  - Logging each file open (size, object and point counts, read and parse time) would be useful. That timing happens
    inside `DocumentSession`, so the line needs a diagnostics port in the Editor. That is a follow-up.
  - F1 commits the text being typed even when another dialog is already open, rather than only once the About guard has
    passed.
  - `BringToFront` checks the handed-over path with `LaunchArguments` in the window rather than in the Editor (ADR 0004).
  - The AppUserModelID and the relaunch command were not checked by hand. They need the launcher, which comes in phase 6.

**2026-11-26, from ticket 37:** the AppUserModelID and the relaunch command are now checked, by
`tests/ui-drivers/Check-ShellIdentity.ps1` against the single-file exe. Every property is as expected, both through the
launcher and with the app started directly.
