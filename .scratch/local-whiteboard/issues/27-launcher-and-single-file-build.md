# 27: Launcher and single-file build

**What to build:** One `LocalWhiteboard.exe` built from this repository:

- a launcher project, `src/LocalWhiteboard.Launcher`: it unpacks the embedded app to
  `%LOCALAPPDATA%\LocalWhiteboard\app\<id>\`, sets the launcher variable, registers the `.localwhiteboard` file type
  per user, supports `--register` and `--unregister`, and removes the unpacked folders of other builds;
- a single-file build script (publish, zip, embed, try native AOT then fall back to a trimmed single file) and an icon
  script.

**Blocked by:** 26

**Status:** done

**Reference:** `docs/product-spec.md` section 5.

- [x] The launcher builds under the analyzers, and its pure parts (payload id, paths, argument handling) are tested.
- [x] The architecture tests know the launcher as a stand-alone project: it references none of the layers, and no layer
      references it. Today they reject any `src` project that isn't one of the five layers (noted while reviewing
      ticket 01).
- [x] The build script produces the exe without writing outside a given output folder, and the version comes from one
      place.
- [x] The smoke scripts (`Smoke-Exe.ps1`, `Smoke-ExeUse.ps1`) pass against the new exe with a private data folder.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-26, closing:**
- **Launcher:** it is in `src/LocalWhiteboard.Launcher` (`net10.0-windows`, the exe named `LocalWhiteboard`).
  - **Pure parts:** `LaunchCommandParser`, `AppArguments`, `InstallLayout`, `PayloadId` and `FileTypeEntries`.
  - **Impure parts:** `Installer`, `FileType`, `Payload`, `Native` and `Program`, each kept at complexity 3 or less.
  - **Tests:** `tests/LocalWhiteboard.Launcher.Tests`, 32 of them, covering the pure parts and, against a temporary
    folder, the unpack and the removal of old builds. The registry writes and the message boxes have no automated
    test; the smoke run covered them.
- **Architecture:** `LayerRules` knows stand-alone projects. The launcher may target Windows, must reference no layer,
  and no layer may reference it.
- **Version in one place:** `<Version>` moved from the App's project to `src/Directory.Build.props`, so the app and
  the launcher both take it. `IncludeSourceRevisionInInformationalVersion=false` keeps the product version at a plain
  "1.0.0". Without it, the SDK appends the commit in a git repository.
- **Scripts:**
  - `tools/build-single-exe.ps1 [-OutputFolder]` defaults to `artifacts\single-exe`. All of its work happens in that
    folder, and the scratch `work\` folder is removed at the end, leaving only the exe.
  - `tools/make-icon.ps1` writes the App's Assets, and its contact sheet to `artifacts\`. It reproduces the committed
    `app.ico` and `app-256.png` byte for byte.
- **Checked for real:**
  - The build script made the exe with native AOT. A marker-file check found nothing written in the repository
    outside the output folder.
  - Both smoke scripts passed against the new exe with private data folders. They were run from copies in the
    scratchpad, because ticket 28 sets up the driver scripts' folder. The results:
    - the app opened the board;
    - the turned rectangle's angle is 90;
    - snap is saved on;
    - the new rectangle is on 40-unit lines.
  - `--register` and `--unregister` both work.
  - The owner approved the run. Before it, the `.localwhiteboard` association was exported, and afterwards it was
    restored byte for byte. The run removed an older unpacked build, as the launcher should.
  - The last change after that run (`Program.Execute` split out of `Main` for the CRAP check) moved code only. The exe
    was not rebuilt for it.
- **After the code review:**
  - **Kept simple:** the payload id is only trimmed (a stricter check had been added). The missing-zip message is the
    plain one. `TryDelete` catches every failure per folder, so one locked folder never stops the others.
  - **New tests:** the unpack and the removal of old builds are now tested (`Installer.EnsureUnpacked` takes the zip
    as a `Func<Stream>`).
  - **Cleanups:**
    - TOOLSET.md is updated: three Windows projects, the shared version, the stand-alone rule, the launcher tests and
      the scripts.
    - The script loop variables and collections are renamed per CC0019.
    - `Program` uses a switch.
    - The messages use `FileTypeEntries.Extension`.
- **Product spec corrected:** section 5 and the known-limitations list said old unpacked versions are never cleaned up,
  but `Installer.RemoveOtherVersions` removes them. Ticket 33 has a comment with the evidence. Its decision is still the
  owner's.
- **Known and left as they are:**
  - `BoardFileScaleTests.A_million_points_save_and_open_in_well_under_a_second_each...` failed twice in the gate's
    coverage run, with saves of 1.09 s against a 1 s limit. It passes alone in 4 s and passed in the later gate runs.
    The margin is tight under coverage, and one more test project now runs alongside it.
  - The launcher project has no `DebugType=none`, so test coverage can read its PDB. The build script passes
    `-p:DebugType=none`, so the shipped exe carries no PDB.
