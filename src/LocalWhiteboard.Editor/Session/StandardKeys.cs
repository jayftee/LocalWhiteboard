using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Properties;
using LocalWhiteboard.Editor.Selection;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Session;

/// <summary>The board's keyboard shortcuts (product spec 2.14). Each tool adds its key here, and nowhere else.</summary>
internal static class StandardKeys
{
    /// <summary>Binds every shortcut to its command on the session.</summary>
    /// <param name="keys">The key map to fill.</param>
    /// <param name="session">The session the commands act on.</param>
    public static void Bind(KeyMap keys, EditorSession session)
    {
        keys.OnPressPassingOn(new KeyInput(Key.V), () => session.SetTool(SelectTool.Instance));
        keys.OnPressPassingOn(new KeyInput(Key.Q), () => session.SetTool(LassoTool.Instance));
        keys.OnPressPassingOn(new KeyInput(Key.H), () => session.SetTool(PanTool.Instance));
        keys.OnPressPassingOn(new KeyInput(Key.P), () => session.SetTool(InkTool.Pen));
        keys.OnPressPassingOn(new KeyInput(Key.N), () => session.SetTool(InkTool.Pencil));
        keys.OnPressPassingOn(new KeyInput(Key.L), () => session.SetTool(InkTool.Highlighter));
        keys.OnPressPassingOn(new KeyInput(Key.E), () => session.SetTool(EraserTool.Instance));
        keys.OnPressPassingOn(new KeyInput(Key.S), () => session.SetTool(ShapeTool.Instance));
        keys.OnPressPassingOn(new KeyInput(Key.T), () => session.SetTool(TextTool.Instance));
        keys.OnPressPassingOn(new KeyInput(Key.M), () => session.SetTool(NoteTool.Instance));
        keys.OnPressPassingOn(new KeyInput(Key.I), () => session.SetTool(ImageTool.Instance));

        keys.OnPressPassingOn(new KeyInput(Key.G), session.ToggleSnap);
        keys.OnPressPassingOn(new KeyInput(Key.R), session.ToggleRuler);

        keys.OnPress(new KeyInput(Key.Space), session.PressSpace);
        keys.OnRelease(Key.Space, session.ReleaseSpace);

        keys.OnPress(new KeyInput(Key.Number0, Modifiers.Control), session.ResetZoom);

        keys.OnPress(new KeyInput(Key.Z, Modifiers.Control), session.Undo);
        keys.OnPress(new KeyInput(Key.Z, Modifiers.Control | Modifiers.Shift), session.Redo);
        keys.OnPress(new KeyInput(Key.Y, Modifiers.Control), session.Redo);

        var document = session.Document;
        keys.OnPress(new KeyInput(Key.N, Modifiers.Control), () => _ = document.NewAsync());
        keys.OnPress(new KeyInput(Key.O, Modifiers.Control), () => _ = document.OpenAsync());
        keys.OnPress(new KeyInput(Key.S, Modifiers.Control), () => _ = document.SaveAsync());
        keys.OnPress(new KeyInput(Key.S, Modifiers.Control | Modifiers.Shift), () => _ = document.SaveAsAsync());

        var clipboard = session.Clipboard;
        keys.OnPress(new KeyInput(Key.C, Modifiers.Control), clipboard.Copy);
        keys.OnPress(new KeyInput(Key.X, Modifiers.Control), clipboard.Cut);
        keys.OnPress(new KeyInput(Key.V, Modifiers.Control), () => _ = clipboard.PasteAsync());
        keys.OnPress(new KeyInput(Key.C, Modifiers.Control | Modifiers.Shift), () => _ = clipboard.CopyAsPictureAsync());

        var commands = session.Commands;
        keys.OnPress(new KeyInput(Key.Delete), commands.Delete);
        keys.OnPress(new KeyInput(Key.Backspace), () => session.Drawing.TakeBackOr(commands.Delete));
        keys.OnPress(new KeyInput(Key.D, Modifiers.Control), commands.Duplicate);
        keys.OnPressPassingOn(new KeyInput(Key.CloseBracket), commands.BringToFront);
        keys.OnPressPassingOn(new KeyInput(Key.OpenBracket), commands.SendToBack);
        keys.OnPress(new KeyInput(Key.CloseBracket, Modifiers.Control), commands.BringForward);
        keys.OnPress(new KeyInput(Key.OpenBracket, Modifiers.Control), commands.SendBackward);
        keys.OnPress(new KeyInput(Key.A, Modifiers.Control), commands.SelectAll);
        keys.OnPress(new KeyInput(Key.G, Modifiers.Control | Modifiers.Shift), commands.Group);
        keys.OnPress(new KeyInput(Key.U, Modifiers.Control | Modifiers.Shift), commands.Ungroup);
        keys.OnPressPassingOn(new KeyInput(Key.Escape), session.CancelGestureAndClearSelection);
        keys.OnPress(new KeyInput(Key.Escape, Modifiers.Control), session.CancelGestureAndClearSelection);
        keys.OnPressPassingOn(new KeyInput(Key.Enter), session.Drawing.Finish);
        keys.OnPress(new KeyInput(Key.F2), session.TextEdit.EditSelected);
        BindTextStyles(keys, session.PanelCommands);
        BindNudges(keys, commands, Modifiers.None, 1f);
        BindNudges(keys, commands, Modifiers.Shift, 10f);
        BindRotations(keys, commands);
    }

    /// <summary>
    /// Binds the keys the board takes while a text or note is being edited: Escape commits and then clears the selection,
    /// and the text style shortcuts.
    /// </summary>
    /// <param name="keys">The key map to fill.</param>
    /// <param name="session">The session the commands act on.</param>
    public static void BindWhileEditing(KeyMap keys, EditorSession session)
    {
        keys.OnPress(new KeyInput(Key.Escape), () =>
        {
            session.TextEdit.Commit();
            session.Commands.ClearSelection();
        });
        BindTextStyles(keys, session.PanelCommands);
    }

    private static void BindTextStyles(KeyMap keys, PanelCommands commands)
    {
        keys.OnPress(new KeyInput(Key.B, Modifiers.Control), commands.ToggleBold);
        keys.OnPress(new KeyInput(Key.I, Modifiers.Control), commands.ToggleItalic);
        keys.OnPress(new KeyInput(Key.U, Modifiers.Control), commands.ToggleUnderline);
    }

    private static void BindNudges(KeyMap keys, SelectionCommands commands, Modifiers modifiers, float step)
    {
        keys.OnPress(new KeyInput(Key.Left, modifiers), () => commands.Nudge(-step, 0));
        keys.OnPress(new KeyInput(Key.Right, modifiers), () => commands.Nudge(step, 0));
        keys.OnPress(new KeyInput(Key.Up, modifiers), () => commands.Nudge(0, -step));
        keys.OnPress(new KeyInput(Key.Down, modifiers), () => commands.Nudge(0, step));
    }

    private static void BindRotations(KeyMap keys, SelectionCommands commands)
    {
        keys.OnPress(new KeyInput(Key.Left, Modifiers.Control), commands.RotateLeft);
        keys.OnPress(new KeyInput(Key.Right, Modifiers.Control), commands.RotateRight);
        keys.OnPress(new KeyInput(Key.Left, Modifiers.Control | Modifiers.Shift), commands.RotateStepLeft);
        keys.OnPress(new KeyInput(Key.Right, Modifiers.Control | Modifiers.Shift), commands.RotateStepRight);
        keys.OnPress(new KeyInput(Key.Up, Modifiers.Control), commands.SetAngleToZero);
    }
}
