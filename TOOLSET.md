# Toolset

This project's static-analysis and tooling baseline was applied by the `init-csharp-project` Claude
Code skill. This file exists because a `README.md` here would be the project's own — this one is
scoped purely to "what did the skill drop in, what does each thing depend on, and why." If a step
below doesn't make sense, or a rule fires and you don't know which of the four analyzer layers owns
it, start here before digging into any single file.

Nothing in this file is enforced by tooling — it's documentation only. If you change one of the files
below, update this file's description of it too, or a future reader (human or agent) will be working
from a stale picture.

## The dependency shape, in one paragraph

`Directory.Build.props` is the hub: MSBuild auto-imports it into every `.csproj` at or below this
folder, and it's the only file that actually references the other analyzer-settings files
(`stylecop.json`, `cleancoders.json`) and pulls in the analyzer packages themselves. `.editorconfig`
is independent of that — it's discovered by IDEs/analyzers via their own upward directory walk — but
its diagnostic-severity lines (`dotnet_diagnostic.CC0042.severity`, etc.) only mean anything once the
matching analyzer package is actually referenced, so the two files are coupled in practice even though
neither literally points at the other. `nuget.config`, if present, is what lets one of those packages
(`CleanCoders.Analyzers`) resolve at all.

## Files

### `.editorconfig`

Formatting, naming, and diagnostic-severity rules for every layer below — `CA` (OOB Roslyn), `SA`
(StyleCop), `CC` (CleanCoders.Analyzers). Discovered automatically by MSBuild, Roslyn, and every
mainstream IDE via an upward directory walk from any file being edited/built — no reference to it
exists anywhere else, and it doesn't need a `.csproj` to already exist to take effect once one shows
up beneath it.

Depends on nothing. Everything below depends on *it* being tuned correctly once their packages are
referenced — most severities here are inert no-ops until the matching analyzer is actually installed.

Known gaps carried over from setup, not yet resolved by real project use:
- `VSTHRD*` (`Microsoft.VisualStudio.Threading.Analyzers`) has zero severity overrides here — those
  rules fire at whatever the analyzer defaults to.
- `CA1416` (platform compatibility) and `CA1515` (types can be made internal) are suppressed via
  `Directory.Build.props`'s `NoWarn`, not here. These were bootstrap suppressions, waiting on a
  platform and API-surface decision.
  - **`CA1416` is back on** in `LocalWhiteboard.Rendering` and `LocalWhiteboard.App`, whose platform is now
    decided (Windows 10 1809 and later), and in the stand-alone `LocalWhiteboard.Launcher`, which targets Windows.
    The platform-free projects don't call platform APIs, so it means nothing there.
  - **`CA1515` is still off**: no layer's public surface has been decided yet. Revisit it when the Domain
    gets its first types.
- `AnalysisMode=AllEnabledByDefault` (set in `Directory.Build.props`) means this project starts
  maximally noisy on `CA` rules by design — expect a first-build wave of warnings; suppress
  individually here as false positives surface, don't turn the mode back down.

### `Directory.Build.props`

Repo-root MSBuild properties, auto-imported into every project beneath this folder — no `<Import>`
needed anywhere. This is the file that actually wires the four analyzers together:

1. **OOB Roslyn/`NetAnalyzers` (`CA` rules)** — via `EnableNETAnalyzers`/`AnalysisLevel=latest`/
   `AnalysisMode=AllEnabledByDefault`. No package reference; built into the SDK.
2. **`Microsoft.VisualStudio.Threading.Analyzers`** (pinned version — check the `PackageReference` in
   this file for the exact one currently in use) — async/threading rules (`VSTHRDxxx`). Resolves from
   nuget.org normally.
3. **`StyleCop.Analyzers`** (pinned version — see the `PackageReference`) + `AdditionalFiles` link to
   `stylecop.json` next to this file. Resolves from nuget.org normally.
4. **`CleanCoders.Analyzers`** (pinned version — see the `PackageReference`) + `AdditionalFiles` link
   to `cleancoders.json`. **Does not resolve from nuget.org** — needs the local feed at
   `C:\_LocalNuGet` on the machine building this project, either registered machine-wide or via this
   project's own `nuget.config` (see below). If `dotnet restore` fails specifically on this package,
   that feed is the first thing to check.

Also sets `Nullable`, `ImplicitUsings`, `LangVersion=latest`, `EnforceCodeStyleInBuild` (without this,
`.editorconfig`'s `IDE0xxx` rules only show as IDE squiggles and never fail `dotnet build`), and
`GenerateDocumentationFile=true` (every public member needs a doc comment, repo-wide, unless a project
opts out locally). A handful of bootstrap `NoWarn`s live here too (`SA0001`, `SA1633`/`SA1636` file
headers, `SA1516`, `SA1101`, `SA1309`, `CA1416`, `CA1515`) — each has a comment explaining why in the
file itself; don't remove one without reading its comment first. (`CA1416` is turned back on in the three
Windows projects; see the known gaps above.)

`src/Directory.Build.props` imports this file and adds two things kept in one place:
- the product's `Version`, which the app and the launcher both take, and which the single-file build reads (the SDK
  is told not to append the commit, so the product version reads plain "1.0.0");
- the versions of the Windows packages that Rendering and App share (Windows App SDK, Windows SDK build tools,
  Win2D), so a version bump is one edit.

**Rendering is a deliberate exception.** It references the Windows App SDK (which contains WinUI) because
Win2D depends on it, even though the spec says nothing below the App references WinUI. The architecture tests
check Windows packages only in the three platform-free layers, so this reference is allowed. Ticket 22 should
keep Rendering's code free of XAML/WinUI types.

Depends on: nothing (it's the root of the dependency graph below it). Everything else's wiring flows
*from* this file.

### `stylecop.json`

`StyleCop.Analyzers`' own settings — using-directive placement (outside namespace), no Hungarian
prefixes, member ordering, file-header format. Referenced by `Directory.Build.props`'s
`AdditionalFiles` entry; without that reference, `StyleCop.Analyzers` would fall back to its classic
defaults (e.g. usings *inside* the namespace) and silently ignore this file.

`documentationRules.companyName` is set to `"jayftee"` (replacing the shipped `"Acme"` placeholder).
It is currently inert because `Directory.Build.props` suppresses the file-header rules
(`SA1633`/`SA1636`) that would consume it; it will take effect if those rules are ever turned back on.

### `cleancoders.json`

`CleanCoders.Analyzers`' rule parameters (max method lines, max method arguments, max class lines,
etc. — see the file itself for the full current set). Referenced the same way as `stylecop.json`, via
`Directory.Build.props`'s `AdditionalFiles`. Validated against the analyzer's own embedded schema at
build time (`CleanCoders.Analyzers` 0.2.1+) — a `CCCFG001`/`CCCFG002`/`CCCFG003` diagnostic means this
file has a value below the schema's minimum, an unrecognized property, or isn't valid JSON,
respectively.

Only a subset of `CleanCoders.Analyzers`' rules are actually enabled at any given severity — that's
controlled in `.editorconfig` (`dotnet_diagnostic.CC####.severity`), not here. This file only supplies
*parameters* for whichever rules are turned on there.

### `.gitignore`

Standard .NET ignores — `bin/`/`obj/`/`out/`, IDE junk (`.vs/`, `.idea/`, `.vscode/` except
`extensions.json`), user-specific files (`*.user`, `*.suo`), NuGet packages, test results, and a few
"never commit these" patterns (`*.pfx`, `*.snk`, `secrets.json`, `.env`, `appsettings.*.local.json`).
If this project already had a `.gitignore` before the skill ran, only the missing lines were appended
under a `# from init-csharp-project` header — check there first if something looks duplicated.

Depends on nothing; nothing depends on it besides `git` itself.

### `nuget.config` *(present only if this project couldn't already resolve `CleanCoders.Analyzers`)*

Adds `C:\_LocalNuGet` as a package source under the key `LocalCleanCoders`, specifically so
`CleanCoders.Analyzers` (referenced in `Directory.Build.props`, see above) can restore — it's not
published to nuget.org. `Microsoft.VisualStudio.Threading.Analyzers` and `StyleCop.Analyzers` don't
need this; they resolve from nuget.org as normal regardless of whether this file exists.

If this file is absent from this project, `C:\_LocalNuGet` was already resolvable some other way (a
machine-wide NuGet source) at the time the skill ran.

### `.config/dotnet-tools.json` *(present only if a local tool was installed by the skill)*

The standard .NET local-tool manifest — records which CLI tools (and exact versions) this project
expects, restorable via `dotnet tool restore` on any machine/CI runner without a global install. Not
specific to this skill's payload; any `dotnet tool install --local` writes here. Currently lists
`Crap4DotNet` (see below), pinned at whatever version is recorded in the manifest — check there for
the exact version rather than assuming it matches what's written in this doc.

### `Crap4DotNet` (a local tool, not a static file)

A CRAP-score reporter — `complexity(m)² × (1 − coverage(m))³ + complexity(m)` — flagging methods that
are both complex *and* poorly tested. **Not part of the four analyzers above and not wired into
`Directory.Build.props`**: it plays no role in `dotnet build` at all. It's a CLI tool, run on demand:

```
dotnet tool restore
dotnet dotnet-crap analyze --run-tests --threshold 30 --output crap-report.json
```

(`--run-tests` has it execute the test suite itself to produce coverage; alternatively point it at an
existing Cobertura XML file, e.g. from `coverlet`. A `diff` subcommand compares two reports, useful
before/after a refactor.)

Use `dotnet dotnet-crap ...`, not `dotnet tool run dotnet-crap ...` — confirmed that the latter has
`dotnet tool run` itself swallow a trailing `--help` and print its own generic help instead of
forwarding it to the tool. `dotnet dotnet-crap` is the form the tool's own install message recommends
and the one confirmed to work.

It has **no project-level config file** — everything above is CLI flags, re-specified on every
invocation. If a fixed threshold or standard invocation needs to be remembered project-to-project,
that has to live in a wrapper script, a `Makefile`/task-runner target, or a documented command
somewhere in this project — the tool itself has nowhere to persist it.

Since version 0.2.0, `--help` mentions a `crap4dotnet-config.json` (`crap.threshold`), so the "no config
file" statement above may be out of date. This project doesn't use one: its threshold is set by the quality
gate below.

**Known limitation (0.2.0):** an iterator method (`yield return`) is reported at **0% coverage** however
well it's tested, because the coverage is recorded against the hidden state-machine class the compiler
generates, and the tool doesn't connect it back to the method. A branchy iterator can therefore fail the
gate while fully tested. Build and return a list instead.

The same goes for `async` methods, including the async lambdas inside them: their branches count towards the
method, at 0% coverage. Keep each `async` method at complexity 3 or below, and move its decisions into ordinary
methods or properties that it calls.

### `dotnet-coverage` (a local tool)

Microsoft's coverage collector, in `.config/dotnet-tools.json` next to Crap4DotNet. It produces the Cobertura
XML that the quality gate and Crap4DotNet read. It's used instead of the coverlet collector, because
coverlet reported nothing with this SDK.

### The quality gate: `tools/quality-gate.ps1`

The single check every ticket must pass (see `.scratch/local-whiteboard/spec.md`, "Definition of
Done"):

```
pwsh tools\quality-gate.ps1            # or -Configuration Release
```

1. Builds the whole solution from scratch (`--no-incremental`) with warnings as errors, so any analyzer
   warning fails the gate.
2. Runs every test, including the `Slow` ones, under `dotnet-coverage`, and writes
   `artifacts/coverage.cobertura.xml`.
3. Requires at least **90% line and 85% branch coverage** for each of `LocalWhiteboard.Domain`,
   `.Persistence` and `.Editor`.
   - A project with no source files yet has nothing to cover, and the gate says so.
   - A project with source files that no test loads fails the gate.
4. Requires **no method with a CRAP score above 15**, anywhere in the solution (`artifacts/crap.json`).
   - Untested UI code is included. A method with no coverage scores CC² + CC, so untested methods must
     stay at cyclomatic complexity 3 or less.

It exits 0 on a pass. On a failure it exits 1 and lists every failure. Each failure path was checked once
by temporarily adding untested and partly tested code to Domain:

| Temporary code | The gate reported |
|---|---|
| a one-line `if` | a StyleCop error, so the build step failed |
| no test at all | "no coverage at all" |
| one test | coverage of 44% lines and 30% branches |
| a branchy method | CRAP 42.0, and 18.4 with one test |

### The architecture tests: `tests/LocalWhiteboard.Architecture.Tests`

These tests read every `src/*.csproj` and enforce the layering:
- Projects may reference only the layers below them, in the order Domain → Persistence → Editor →
  Rendering → App.
- The platform-free layers (Domain, Persistence, Editor) may not target Windows, turn on WinUI, WPF or
  WinForms, or reference a Windows App SDK, Windows SDK or Win2D package.
- `LocalWhiteboard.Launcher` is a stand-alone project, not a layer: it references none of the layers, and no
  layer references it. Any other `src` project that is neither fails the tests.

The seam is the project files, so a bad reference fails the tests as soon as it is added, even before any
code uses it. A Windows dependency that arrives *transitively*, through an otherwise allowed package, isn't
caught.

The tests also hold the logging rule (ADR 0010): only the App and the launcher may reference Serilog, and the Domain may
not reference the logging abstractions; the other layers log through them.

### `tests/Directory.Build.props`

Imports the root `Directory.Build.props`, then adds the test framework (xUnit 2.9, the VSTest adapter,
`Microsoft.NET.Test.Sdk`) to every test project. Test projects turn off XML documentation, because their
classes and methods are named for the behaviour they check.

### `tests/LocalWhiteboard.Rendering.Tests`

The Windows test project for Rendering. It tests Rendering's pure helpers, and runs Win2D smoke tests that draw offscreen and
read pixels back. It reuses the specimens and the fake text measurer from the Domain tests.

- **Graphics tests** use `[GraphicsFact]` and `[GraphicsTheory]` and carry `[Trait("Category", "Graphics")]`.
  - On a machine where no Win2D device can be created, they are skipped, not failed.
  - Exclude them with `--filter "Category!=Graphics"`.
- **Keep Rendering's methods at cyclomatic complexity 3 or below.** When the Graphics tests are skipped, Rendering has
  no coverage, so each method scores CC² + CC in the CRAP check. A method above 3 would fail the gate on such a machine.
- Rendering's awaits resume on the calling (UI) thread, like the Editor's (ADR 0009), so CA2007 is off for Rendering
  in `.editorconfig`.

### `tests/LocalWhiteboard.Launcher.Tests`

Tests the launcher's pure parts (the command, the arguments passed on, the install paths, the payload id and the
file-type entries) and its unpack and clean-up against a temporary folder. Its log lines are tested too: through a
`Support/LogCollector` Serilog sink, and `LauncherLog`'s format and level switch against a temporary file. It also pins
the log's folder against Persistence's `DataFolders`. The registry writes and the message boxes are not tested; the smoke
scripts cover them against a built exe.

### `tests/ui-drivers`

Scripts that drive the real app (PowerShell, with Python board generators). They start a private
copy of the app (its own `LOCAL_WHITEBOARD_DATA` folder), drive it with real mouse and keyboard input, capture the
window and read the autosave. Each `Run-*.ps1` drives the App's Release x64 build unless `-Exe` names another exe, and
writes to `out\` unless `-Out` names another folder. `Run-All.ps1` runs them all against one exe and saves a
report per script. They are not part of the quality gate: they take the mouse for several minutes and need the desktop. See the folder's `README.md`.

### The app's log: `diagnostics.txt`

The app writes `diagnostics.txt` in its data folder (`%LOCALAPPDATA%\LocalWhiteboard`, or the folder
`LOCAL_WHITEBOARD_DATA` names). It holds one session: the launcher empties it when it starts the app, unless a copy is
running, and an app started without the launcher empties it when it is the first copy. Warnings and errors are always
written, among them every failure the app or the launcher carries on from. Set `LOCAL_WHITEBOARD_DIAG=1` before starting
the app, or the single-file exe, to add the startup line, the open, save, autosave and export timings and the launcher's
steps (Debug), and a frame summary a second (Verbose). See ADR 0010.

### `tools/build-single-exe.ps1`, `tools/build-portable.ps1` and `tools/make-icon.ps1`

- `build-single-exe.ps1 [-OutputFolder <folder>]` publishes the app, zips it, embeds the zip in the launcher (native
  AOT, or a trimmed single file when no C++ linker is found) and writes `LocalWhiteboard.exe` into the folder, by
  default `artifacts\single-exe`. Nothing is written outside that folder, and its scratch work is removed at the end.
- `build-portable.ps1 [-OutputFolder <folder>]` publishes the app framework-dependent (it runs on the installed .NET 10
  runtime and carries the Windows App SDK and Win2D) and zips it, inside one `LocalWhiteboard-<version>` folder with a
  `README.txt`, as `LocalWhiteboard-<version>-portable-win-x64.zip`, by default in `artifacts\portable`. The same rules
  hold: nothing outside the folder, and no scratch work left.
- `make-icon.ps1` draws `src\LocalWhiteboard.App\Assets\app.ico` and `app-256.png`, and a contact sheet of every
  size to `artifacts\icon-preview.png`. The launcher takes the same icon.

### `docs/`, `src/`, `tests/`

At first an empty folder skeleton at the project root, created if not already present. `src/` now holds the
solution's layer projects, and `tests/` its test projects (see `LocalWhiteboard.slnx`).
