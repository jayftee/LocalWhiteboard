# 37: Check the shell identity and the relaunch command against the single-file exe

**What to build:** A script that proves the taskbar identity works when the app is started through the launcher, so that
a pin survives an update (user story 48). Ticket 26 implemented this but couldn't check it, because the launcher came
later (ticket 27).

The script goes in `tests/ui-drivers` (for example `Check-ShellIdentity.ps1`) and follows the smoke scripts: it takes
`-Exe` and `-Out` and uses a private `LOCAL_WHITEBOARD_DATA`. It reads the window's property store
(`SHGetPropertyStoreForWindow`, through `Add-Type` or Python) and checks:

| Started | Property | Expected |
|---|---|---|
| through the single-file exe | `System.AppUserModel.ID` (pid 5) | `jayftee.LocalWhiteboard` |
| through the single-file exe | `RelaunchCommand` (pid 2) | the launcher exe's full path, in quotes |
| through the single-file exe | `RelaunchIconResource` (pid 3) | `<launcher path>,0` |
| through the single-file exe | `RelaunchDisplayNameResource` (pid 4) | the app's display name |
| the App exe directly | `System.AppUserModel.ID` | `jayftee.LocalWhiteboard` |
| the App exe directly | the three relaunch properties | not set |

**Before running it:** the launcher registers the `.localwhiteboard` file type under HKCU. As in ticket 27, export the
association first and restore it afterwards, and get the owner's approval before the run.

**Blocked by:** 27

**Status:** done

**Reference:** `App/Platform/ShellIdentity.cs`; `docs/product-spec.md` section 2.11 ("Shell identity"); ticket 26
("Known and left as they are").

- [x] The script checks every row of the table and reports each one as passed or failed.
- [x] It passes against an exe built by `tools/build-single-exe.ps1`, and the file association is restored byte for byte
      afterwards.
- [x] The UI-driver README lists the script.
- [x] Ticket 26's "not checked by hand" note gets a comment that points here.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-26, decided by the owner:** check the properties with a script, rather than pinning by hand.

**2026-11-26, closing:** done. `tests/ui-drivers/Check-ShellIdentity.ps1 -Exe <file> [-AppExe <file>] [-Out <folder>]`:
- It reads the window's `System.AppUserModel` properties with `SHGetPropertyStoreForWindow` and `PropVariantToStringAlloc`,
  compiled with `Add-Type`. A property counts as not set only when the store gives an empty variant (`VT_EMPTY`). An
  empty string would fail the "not set" rows.
- It refuses to start while any copy of the app is running, as the copy under test is found as a new process with a
  window.
- It starts the single-file exe, then the app exe directly, each with its own `LOCAL_WHITEBOARD_DATA`.
  `LOCAL_WHITEBOARD_LAUNCHER` is removed from both children's environment. `-AppExe` defaults to the app the launcher
  unpacked and started, so both runs use the same build.
- It sends no input, closes only the processes it started, and gives one PASS or FAIL line per check. The exit code is
  the number of failures.
- **The association:** it exports `HKCU\Software\Classes\.localwhiteboard` and `LocalWhiteboard.Board` before the run.
  Afterwards, in a `finally`, it deletes them and imports the export. It then exports again and compares the files'
  hashes, so a restore that isn't byte for byte fails the run.
- **Run with the owner's approval** against `artifacts\single-exe\LocalWhiteboard.exe` (build `a4389e13ecdd9759`). All
  nine checks passed:
  - Through the launcher: the ID `jayftee.LocalWhiteboard`, the relaunch command `"<launcher>"`, the icon
    `<launcher>,0`, and the name `Local Whiteboard`.
  - Directly: the same ID, and none of the three relaunch properties.
  - The association was restored byte for byte.
- **A first run failed** on the direct start: the script read the app's path after it had closed. It now reads it while
  the app runs.
- **Note:** ticket 36's hand run had already re-registered the file type at the artifacts exe, without an export first.
  This run restored that state, not the one before ticket 36, which is lost. The owner was told before approving the
  run. Running a real copy of the app re-registers the association at that copy.
- **Review** (standards and spec, in parallel). Fixed:
  - the closing comment described empty values wrongly;
  - a copy already running could be mistaken for the one under test, so the script now refuses to start;
  - the association was restored without waiting for the launcher to finish, so it now waits for it;
  - the path checks were case-sensitive;
  - `$before` held several ids under a singular name;
  - `Start-App` and `Stop-App` clashed with `AppDriver.ps1`'s functions;
  - the property ids were bare numbers;
  - a run that threw lost the failure count. It now counts as a failure, and the exit code stays the number of failures.

  Run again after these fixes: still nine PASS lines, and the association restored byte for byte.

  Kept: the start-and-wait loop repeats `Smoke-Exe.ps1`'s; moving it into `AppDriver.ps1` would change the smoke scripts
  too.
