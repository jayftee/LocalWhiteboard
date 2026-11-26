---
status: accepted
---

# Layered solution with one-way dependencies

A WinUI app easily ends up with the tool behaviour, the commands, the view maths and the save policy in its main window,
where none of it can be tested. This app is split into five layers instead:
- **Domain**, **Persistence** and **Editor**: plain `net10.0`, with no Windows types;
- **Rendering**: Win2D;
- **App**: the WinUI shell.

Each layer may reference only layers below it. With the editor's decisions out of the window, they can be tested
without a window or a graphics device.

## Considered Options

- **Fewer projects, with the layers as namespaces inside one project.** Rejected: a namespace can't stop a reference to
  WinUI, so the rule would erode quietly.
- **MVVM inside the App project.** Rejected: the view models would still sit in a Windows project, so their tests would
  need the Windows SDK.

## Consequences

- **The rule is tested.** The architecture tests read every project file. They reject an upward or sideways reference,
  and any Windows, WinUI or Win2D dependency in the three platform-free layers.
- **Not exactly one step down.** Rendering references Domain and Editor, and App references every layer. "Only below"
  means never upward, not "exactly one step down".
- **Rendering references the Windows App SDK**, which contains WinUI, because Win2D needs it. Its code still shouldn't
  use XAML types.
- **The editor is named "Editor", not "Application"**, because `Application` would clash with WinUI's base class of the
  same name.
