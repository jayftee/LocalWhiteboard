# Driving the real app

The headless tests (the other projects under `tests\`) cannot draw or click. These scripts check what only the real app can
show: they start a **private copy** of the app (its own `LOCAL_WHITEBOARD_DATA` folder, so it never touches real work and
never joins a running copy), drive it with real mouse and keyboard input, capture the window, and read the autosave to
check the actual numbers.

Button positions are in one table, `$UI` in `AppDriver.ps1` (read from a capture of the 1280 x 800 window); change them there if the layout changes.
The buttons and menu items that have no place there are found by their accessible name instead, through UI Automation
(`Find-Named`, `Press-Named`, `Test-NamedEnabled`), and still clicked with the real pointer.

Build the app first, from the repository root:

    dotnet build src\LocalWhiteboard.App -c Release -p:Platform=x64

Every `Run-*.ps1` script drives that build (`src\LocalWhiteboard.App\bin\x64\Release\...\LocalWhiteboard.exe`) unless
`-Exe <file>` names another one. Everything they produce goes to `out\` (not kept), or to the
folder given with `-Out <folder>`.

## Running them all

`Run-All.ps1` makes the four test boards and runs every `Run-*.ps1` script against one exe, saving each script's report
as `<script>.txt` beside its snapshots (`-Only Turning,Snap` runs just those). It leaves out `Capture-App.ps1`, which
is a tool to look with, and the two smoke scripts and `Check-ShellIdentity.ps1`, which need a built single-file exe.

    .\Run-All.ps1 -Out out\run

## The scripts

| Script | What it does |
|---|---|
| `make_board.py <file>` | A board with every object kind at 0, 30, 90 and -45 degrees (to look at how turned objects are drawn). |
| `make_drive_board.py <file>` | A small board with a magenta note at the board origin (the script finds it to know where the board is on screen), a rectangle, an ellipse and some text. |
| `Capture-App.ps1` | Opens a board, optionally sends keys (`-Keys '^a'` for select all), captures the window. |
| `Run-Turning.ps1` | Selects the rectangle, drags the round rotation handle an eighth of a turn, presses the quarter-turn button, undoes twice. Saves `t*.json` / `t*.png`. |
| `Run-Turning2.ps1` | Resizes a turned rectangle by its corner handle, Shift-snaps the ellipse, turns two objects together. Saves `a*` and `b*` files. |
| `make_edit_board.py <file>` | A board with a turned note and a turned text, for checking the edit box. |
| `Run-Editing.ps1` | Double-clicks the turned note and the turned text, types into each, and presses Escape. Saves `e*` files; the screenshots show the edit box turned with the object. |
| `Run-Handles.ps1` | Drags each of the eight handles of the rectangle, a side handle of a turned rectangle, and a side handle with two objects selected. Saves `h*` files; the expected corners are in the script's comments. |
| `Run-Cursors.ps1` | Reads the real system cursor with the pointer over each tool's idle board, a selection, its eight handles and the round handle, and while moving, resizing, marqueeing and panning. Prints one line per check and a total. |
| `Run-Cursors2.ps1` | The same for a box turned 45 and 135 degrees (each handle's cursor follows its direction on the screen), the turned object's real outline, and the ruler. |
| `Run-CopyPicture.ps1` | Copies the selection, a turned selection and the whole board as pictures (shortcut and toolbar button), reads each picture back off the real clipboard (size and which colours it contains), pastes it, and checks it is still there after the app closes. |
| `Run-Export.ps1` | Clicks Export PNG, types a file name into the Save dialog, and checks the file written is the same picture Copy as picture makes. |
| `make_text_board.py <file>` | A board with one long line of text, a horizontal line and a vertical line, for the text wrap and flat line checks. |
| `Run-TextWrap.ps1` | Selects the text and checks which handles and cursors it has; pulls its side handles in and out (the wrap width, the font, the top corner, the number of lines), a corner (font and width together), edits it, then checks the handles and cursors of a horizontal and a vertical line. Reads the text's box off the capture. |
| `make_format_board.py <file>` | A board with a three-line text, a note with some words and a short text, for the formatting checks. |
| `Run-TextFormat.ps1` | Presses the Bold, Italic, Underline and alignment buttons and the Ctrl+B/I/U shortcuts on a text, a note, a text being edited and new text, reads the saved keys and measures the lines on the board (width, middles, right edges, an underline row). |
| `Run-EditEntry.ps1` | Starts editing a text or note every way there is (double-click, F2, a click with the Text tool or the Note tool, after pressing a panel button, with two texts selected) and judges by what typing does; also that a click on empty board still makes a new text or note. Uses `make_format_board.py`. |
| `Run-Actions.ps1` | Presses every button of the right-hand actions panel (arrange x4, Duplicate, Turn left/right, Delete) and checks the order, the count and the angle in the saved board; also that the panel is hidden with nothing selected. |
| `Run-Groups.ps1` | Builds selections with Ctrl+click, Shift+click and a Ctrl marquee; groups and ungroups with Ctrl+Shift+G, Ctrl+Shift+U and the buttons (nesting one level); checks the buttons grey out when they can't act, that a click on a member picks the group and a drag moves it whole, and that Ctrl+drag copies a group as a new group; runs all six aligns against the reference and with one object; then saves a grouped board, opens it again and checks it is still grouped. Presses the Group, Ungroup and Align buttons and the Align menu's items by name (`Press-Named`). |
| `Run-Distribute.ps1` | Distributes the note, rectangle and ellipse horizontally and vertically (the vertical one overlapping), checks the positions, the stacking order and one undo, and that the button is greyed out with two picked or a group and one object. |
| `Run-Connectors.ps1` | Draws multi-lines click by click (double-click, Enter, Backspace, Escape); draws two boxes and links them anchor to anchor with a multi-arrow by two clicks (the anchors highlighted while drawing); adds nodes with Alt+click, drags them with and without Shift, removes one with Ctrl+Alt+click; drags an end off its anchor, back, and onto another anchor; moves and deletes a box, picks the line with a marquee, duplicates the diagram, saves it with Ctrl+S, checks the saved file and opens it again. Makes its own board. |
| `Run-Snap.ps1` | Turns snap to grid on (G, the toolbar button) and off, and checks where a drawn shape, a Shift square, a move, a corner and a side resize, a new text and a new note land; that a pen stroke stays free; the Dark button next to it; and that a board saved with snap on opens with it on. |
| `Capture-Readme.ps1` | Retakes the README's screenshots into `docs\images` from the Release build, on the board `make_demo_board.py` makes. Run it after a change to the interface and look at every picture before committing. |
| `make_demo_board.py <file> [--dark]` | The board in the README's screenshots: notes, a flowchart, a bar chart and some ink. |
| `Smoke-Exe.ps1 -Exe <file>` | Runs a **built** single-file exe the way a user would (the launcher unpacks the app first), with a private data folder, captures the window and closes only what it started. |
| `Smoke-ExeUse.ps1 -Exe <file>` | A short real use of a built exe: select, turn, snap on, draw a shape, and reads back what the exe autosaved. |
| `Check-ShellIdentity.ps1 -Exe <file> [-AppExe <file>]` | Reads the window's taskbar identity: started through a **built** single-file exe, the AppUserModelID `jayftee.LocalWhiteboard` and the relaunch command, icon and name pointing at the launcher; started directly (by default the app the launcher unpacked), the same ID and no relaunch properties. It sends no input. The launcher re-registers the `.localwhiteboard` file type, so the script exports the association first and checks it is restored byte for byte. Ask the owner before running it. One PASS or FAIL line per check; the exit code is the number of failures. |
| `show_state.py [--out=<folder>] <name>...` | Prints the saved objects: angle, frame size, centre, and where the corners are on the board. |
| `Run-All.ps1 [-Exe <file>] [-Out <folder>]` | Makes the test boards and runs every `Run-*.ps1` script, one report each (see above). |

Run them from a PowerShell prompt, for example:

    python make_drive_board.py out\drive.localwhiteboard
    .\Run-Turning.ps1
    python show_state.py t1_dragged45 t2_button_right

A mouse wheel turned while a test window is in front zooms the board (two notches once gave 70% and one gave 84%), which would
send the scripts' clicks to the wrong places. Every session therefore starts with Ctrl+0, which puts the board back to 100%; keep
your hands off the mouse while a script runs all the same.

Another program's window can end up in front, or over part of the test window (or the app window can be too short for a position a
script uses: the board at 100% shows only about 600 units down). Before every move of the mouse the driver checks that the window
under that point belongs to the app and that the app is in front, and stops with a message naming the other window if not.

Safety: input is only sent while the app's own window is in front (checked before every click, drag and key). The driver
uses injected absolute mouse input, so the real cursor moves for a few seconds; do not use the mouse while it runs. A
window appears on screen briefly. Only the process the script started is closed.

Expected results are in the comments of each script; for example `Run-Turning.ps1` should report the rectangle at 45, 135,
45 and then 0 degrees.
