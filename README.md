# Local Whiteboard

An offline, infinite-canvas whiteboard for Windows. Microsoft Whiteboard for consumers was retired in October 2026;
Local Whiteboard is built to take its place on your own computer. Draw with a pen or a mouse, add sticky notes, shapes,
text and pictures, and keep every board as a file you own. There is no account, no cloud and no sync, so there is no
service to be retired.

![A board with notes, a flowchart, a bar chart and pen ink](docs/images/overview.png)

## Features

- **Ink that follows your pen.** Pen, pencil and marker (highlighter) strokes, with the line width following the pen's
  pressure. Hold Shift for a straight line. The pen's eraser end erases, whatever tool is active.
- **Shapes, text, sticky notes and pictures.** Rectangles, ellipses, triangles, diamonds, lines, arrows and multi-segment paths, with
  optional fill. A multi-segment path is drawn click by click, ending with a double-click. A line or arrow drawn or dragged onto an object stays attached to it. Free text and notes in bold, italic and underline, aligned left, centre or right. Pictures come from a
  file, a drop or the clipboard.
- **An infinite board.** Pan with the Pan tool, Space or the middle button, and zoom with the wheel or a pinch, from 0.5%
  to 2,000%. Fit brings all your work back into view.
- **Select, move, resize and rotate anything,** with undo and redo for 200 steps.
- **Group, align and distribute.** Group objects so they move as one, line them up by an edge or a centre, or space them
  evenly.
- **Snap to grid, a ruler, a dark board,** and four backgrounds: dots, grid, lines or none.
- **Files that are yours.** Boards are saved as `.localwhiteboard` files, readable JSON with the pictures inside.
  Autosave keeps your work safe between sessions, and saving never leaves a half-written file.
- **Export and share.** Export the board as a PNG, or copy the selection or the whole board as a picture to paste into
  another app.

## A tour

### Select, move, resize and rotate

Pick the Select tool (V) and click an object, drag a box around several, or draw a loop around them with the Lasso
(Q). A selected object shows eight resize handles and a round handle to rotate it; hold Shift to snap to 15°. A line or arrow
shows handles on its ends instead, and is not rotated on its own. The panel
on the right appears with Duplicate, rotate left and right, the four arrange buttons, Group, Ungroup, the Align and
Distribute menus and Delete. The bottom panel shows only the settings that apply to what is selected: here a note's
colour and its text style.

![A rotated sticky note selected, with its handles, the actions panel and the note's colours](docs/images/selection.png)

### Group, align and distribute

Shift+click or Ctrl+click adds an object to the selection or takes it out, and holding either key while you drag a box
or loop adds to what is already selected. Ctrl+drag the selection to drop a copy of it.

- **Group** (Ctrl+Shift+G) makes the selection one group, which moves, copies, deletes and erases as a whole. Groups can
  hold other groups, and are saved with the board. **Ungroup** (Ctrl+Shift+U) takes one level apart.
- **Align** lines the selection up to its left, centre, right, top, middle or bottom. Everything aligns to the first
  object or group you picked, which is outlined more heavily. With a single one selected, it aligns to the rest of the
  board.
- **Distribute** spaces three or more objects or groups evenly, horizontally or vertically. The two at the ends stay
  where they are.

### Write on notes and text

Double-click a note or a text (or press F2) to edit it where it sits, at its zoom and its angle. Ctrl+B, Ctrl+I and
Ctrl+U set bold, italic and underline, and the buttons at the bottom set the alignment. Click anywhere else, or press
Escape, to finish.

![Typing a new line into a sticky note](docs/images/editing.png)

### Dark board, grid and ruler

The contrast button turns the board dark, and the whole window with it; black ink is drawn white so it stays readable.
The ruler (R) can be dragged anywhere and rotated by its round handle. Start a stroke along its edge and the line comes
out straight, as along a real ruler. Snap to grid (G) makes shapes, notes, text, pictures, moves and resizes land on
the 40-unit grid, and is saved with the board.

![The dark board with a grid, and a red line drawn along the ruler's edge](docs/images/dark-ruler.png)

### Files, autosave and About

New, Open, Save and Save as work on `.localwhiteboard` files, starting in `Documents\My Whiteboards`. Double-clicking a
board file opens it in the copy of the app that is already running. Your work is autosaved a moment after every change;
the next launch carries on where you left off, and closing with unsaved work asks Save, Don't save or Cancel. F1 opens
the About box, with the version and build date.

![The About box](docs/images/about.png)

## Keyboard shortcuts

| Keys | Action | Keys | Action |
|---|---|---|---|
| V, Q, H | Select, Lasso, Pan | P, N, L, E | Pen, Pencil, Marker, Eraser |
| S, T, M, I | Shape, Text, Note, Image | R, G | Ruler, Snap to grid |
| Ctrl+Z, Ctrl+Y (Ctrl+Shift+Z) | Undo, Redo | Ctrl+A | Select all |
| Ctrl+C, Ctrl+X, Ctrl+V | Copy, Cut, Paste | Ctrl+Shift+C | Copy as picture |
| Ctrl+D | Duplicate | Delete, Backspace | Delete the selection |
| Ctrl+Shift+G | Group | Ctrl+Shift+U | Ungroup |
| Shift+click, Ctrl+click | Add to or remove from the selection | Ctrl+drag | Copy the selection |
| Arrows (Shift for 10) | Nudge by 1 unit | Escape | Clear the selection, or finish an edit |
| `]`, `[` | Bring to front, Send to back | Ctrl+], Ctrl+[ | Forward, Backward one step |
| Ctrl+Left, Ctrl+Right | Rotate a quarter turn | Ctrl+Shift+Left, Ctrl+Shift+Right | Rotate by 15° |
| Ctrl+Up | Set the angle to 0° | F2 | Edit the selected text or note |
| Ctrl+B, Ctrl+I, Ctrl+U | Bold, Italic, Underline | Ctrl+0 | Zoom to 100% |
| Ctrl+N, Ctrl+O | New, Open | Ctrl+S, Ctrl+Shift+S | Save, Save as |
| Space (held) | Pan | F1 | About |

## Install

Download from the [latest release](https://github.com/jayftee/LocalWhiteboard/releases/latest). Both downloads are for
Windows 10 (version 1809) or later on x64.

### `LocalWhiteboard.exe`: for everyone

One file, about 100 MB, that needs nothing else installed. Copy it anywhere and run it. On first run it unpacks the app
into `%LOCALAPPDATA%\LocalWhiteboard\app` and registers the `.localwhiteboard` file type for your user only, so
double-clicking a board opens it. Later versions clean up after earlier ones, and a taskbar pin keeps working across
updates.

### `LocalWhiteboard-<version>-portable-win-x64.zip`: for developers

A smaller download, about 60 MB, for machines that already have the
[.NET 10 runtime](https://dotnet.microsoft.com/download/dotnet/10.0), which every .NET 10 SDK includes. Unzip it and run
`LocalWhiteboard.exe` from its folder. It carries the Windows App SDK and Win2D itself, so nothing else is needed. It
registers nothing and unpacks nothing elsewhere, so double-clicking a board file won't open it: use Open, or drag the
file onto the window.

### Either way

Neither is code-signed yet, so Windows SmartScreen may ask before the first run.

Your autosave and the app's log (`diagnostics.txt`) are in `%LOCALAPPDATA%\LocalWhiteboard`, shared by both downloads.
Boards you save go where you choose.

## Build from source

You need:
- **Windows and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).** Nothing else is needed to build
  and test the app: the Windows SDK projections, the Windows App SDK, Win2D and the gate's tools all come from NuGet on
  the first build.
- **For the native AOT launcher (optional): the C++ build tools.** Install either Visual Studio or the
  [Build Tools for Visual Studio](https://visualstudio.microsoft.com/downloads/), with
  the **Desktop development with C++** workload; native AOT links with its C++ linker
  ([prerequisites](https://learn.microsoft.com/dotnet/core/deploying/native-aot/#prerequisites)). `build-single-exe.ps1`
  finds them by itself. Without them it falls back to a trimmed self-contained launcher, which works the same but is
  larger and starts more slowly.

```
dotnet build src\LocalWhiteboard.App -c Release -p:Platform=x64   # the app
pwsh tools\build-single-exe.ps1                                    # artifacts\single-exe\LocalWhiteboard.exe
pwsh tools\build-portable.ps1                                      # artifacts\portable\LocalWhiteboard-<version>-portable-win-x64.zip
pwsh tools\quality-gate.ps1                                        # build, tests, coverage and CRAP checks
```

The quality gate builds with every analyzer warning as an error, runs about 3,300 tests, and fails below 90% line and
85% branch coverage for the platform-free projects, or above a CRAP score of 15 for any method.

## How it is built

The app is split into layers that depend only on the layers below them, so the logic can be tested without a window:

| Project | What it holds |
|---|---|
| `LocalWhiteboard.Domain` | What a board is: objects, geometry, history, limits (plain .NET) |
| `LocalWhiteboard.Persistence` | Reading and writing boards, crash-safe saving, autosave (plain .NET) |
| `LocalWhiteboard.Editor` | Tools, gestures, commands, the view, text editing, the ruler, file flows (plain .NET) |
| `LocalWhiteboard.Rendering` | Drawing with Win2D |
| `LocalWhiteboard.App` | The WinUI 3 window, which only passes input on and shows what the Editor decides |
| `LocalWhiteboard.Launcher` | The single-file launcher (native AOT) |

Further reading:
- [docs/product-spec.md](docs/product-spec.md): every feature, the file format and the board limits;
- [docs/adr/](docs/adr/): the design decisions;
- [GLOSSARY.md](GLOSSARY.md): the words the code uses;
- [TOOLSET.md](TOOLSET.md): the analyzers, the tests and the quality gate;
- [tests/ui-drivers/README.md](tests/ui-drivers/README.md): scripts that drive the real app.

## Licence

Local Whiteboard is released under the [MIT License](LICENSE): copy, change, sell or ship it, for any purpose, as long
as the copyright notice and the licence text stay with it. The libraries it builds on (.NET, the Windows App SDK, Win2D and Serilog) keep their
own licences, which also apply to the exe that bundles them.

---

Local Whiteboard is an independent project and is not affiliated with or endorsed by Microsoft.
