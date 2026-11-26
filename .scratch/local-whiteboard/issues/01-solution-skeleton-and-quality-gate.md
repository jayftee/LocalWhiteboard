# 01: Solution skeleton, a first runnable window, and the quality gate

**What to build:** A solution containing every project and test project from the spec, with references following the one-way
dependency rule, that builds clean under the four analyzers. The App opens an empty WinUI window with a Win2D canvas,
which proves that WinUI and Win2D compile under `AllEnabledByDefault`. One quality-gate script builds the solution, runs
all tests with coverage, and fails if the coverage or CRAP thresholds aren't met.

**Blocked by:** None (can start immediately)

**Status:** done

**Reference:** the spec's Implementation Decisions (projects and dependencies).

- [x] The solution contains Domain, Persistence and Editor (`net10.0`), Rendering and App (Windows), and a test project
      for each of Domain, Persistence and Editor. References go App → Rendering → Editor → Persistence → Domain only.
- [x] A test or build check fails if a platform-free project references a Windows, WinUI or Win2D package.
- [x] The App starts and shows an empty window with a canvas, titled "Local Whiteboard". The exe is
      `LocalWhiteboard.exe`, with the version and the build date stamped into it.
- [x] `dotnet-coverage` is installed as a local tool next to Crap4DotNet.
- [x] One script runs the build, the tests, Cobertura coverage, and `dotnet-crap analyze --threshold 15`. It fails if a
      platform-free project is below 90% line or 85% branch coverage, or if any method has a CRAP score above 15.
- [x] The analyzer warnings from the first build are triaged, and each suppression is recorded with its reason (no bare
      `NoWarn`).
- [x] `TOOLSET.md` says how to run the gate.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25: done.**

- **Solution**: `LocalWhiteboard.slnx` (x64) has:
  - Domain, Persistence and Editor (`net10.0`), Rendering (`net10.0-windows10.0.19041.0`, Win2D) and App (WinUI 3,
    unpackaged, self-contained);
  - the Domain, Persistence and Editor test projects (empty until their tickets);
  - `LocalWhiteboard.Architecture.Tests`.
- **Layering**: the architecture tests read the `src/*.csproj` files (the seam chosen for this ticket) and enforce it:
  - **A project may reference only layers below it.** Rendering references Domain and Editor, and App references all
    four. So "only" in this ticket is read as "never upward or sideways", not
    "exactly one step down".
  - **Platform-free layers stay free of Windows.** They may not target Windows, turn on a Windows UI framework, or
    reference a Windows App SDK, Windows SDK or Win2D package.
  - **The tests can catch a broken rule.** 27 tests pass. Breaking the rule on purpose made the expected test fail.
- **The App**: it launched as `LocalWhiteboard.exe` and showed a responding window titled "Local Whiteboard". The exe
  has file version 1.0.0.0, product Local Whiteboard and company jayftee, and the assembly carries
  `BuildDate = 2026-11-25`.
- **The quality gate**, `tools/quality-gate.ps1`:
  - it builds from scratch with warnings as errors, runs the tests under `dotnet-coverage` (a local tool, 18.12.0),
    checks 90% line and 85% branch coverage for each platform-free project, and checks CRAP ≤ 15 over the whole
    solution;
  - temporary probe code proved each failure path: an analyzer warning, code with no coverage, 44% line and 30%
    branch coverage, and CRAP 42.0 and 18.4.
- **Analyzer triage**:
  - CA5392 is suppressed in the App only. It fires on a Windows App SDK source file compiled into the app, and the
    reason is recorded in the project file.
  - CA1724 was fixed by renaming the application class to `WhiteboardApp`.
  - CA1416 is turned back on in Rendering and App, now that their platform is decided.
  - CA1515 stays suppressed until a public surface exists.
- **Also added**:
  - `.gitattributes`, so line endings no longer depend on each machine's `core.autocrlf`;
  - `src/Directory.Build.props`, with the Windows package versions in one place;
  - `tests/Directory.Build.props`, with the test framework.
- **Found along the way**: Crap4DotNet 0.2.0 reports iterator methods (`yield return`) at 0% coverage. This is
  documented in `TOOLSET.md`: return lists instead.
- **Review** (two parallel reviewers, standards and spec). Fixed:
  - the CRAP step could pass on an old report;
  - a missing icon would have crashed startup;
  - the C# files were missing their UTF-8 BOMs;
  - CA1416 was still off in the Windows projects;
  - the Windows package versions were duplicated;
  - doc comments on private members, and some names.

  Accepted and documented:
  - Rendering references the Windows App SDK, because Win2D needs it;
  - the window size and icon came in early, ahead of ticket 24.

  Added to ticket 27: the architecture tests must learn about the stand-alone launcher.
