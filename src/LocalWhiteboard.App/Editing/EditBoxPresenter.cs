using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Editor.Editing;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Rendering.Drawing;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI.Text;

namespace LocalWhiteboard.App.Editing;

/// <summary>
/// Lays the edit box's text box over the text or note being edited, as the session's <see cref="EditBox"/> says, and sends
/// what is typed, and the loss of focus, back to the session.
/// </summary>
internal sealed class EditBoxPresenter
{
    private const double DegreesPerRadian = 180.0 / Math.PI;
    private static readonly string[] _foregroundKeys = ["TextControlForeground", "TextControlForegroundPointerOver", "TextControlForegroundFocused"];
    private static readonly string[] _backgroundKeys = ["TextControlBackground", "TextControlBackgroundPointerOver", "TextControlBackgroundFocused"];
    private static readonly Dictionary<bool, TextWrapping> _wrappings = new() { [true] = TextWrapping.Wrap, [false] = TextWrapping.NoWrap };
    private static readonly Dictionary<bool, FontWeight> _weights = new() { [true] = new FontWeight { Weight = 700 }, [false] = new FontWeight { Weight = 400 } };
    private static readonly Dictionary<bool, FontStyle> _slants = new() { [true] = FontStyle.Italic, [false] = FontStyle.Normal };
    private static readonly Dictionary<TextAlign, TextAlignment> _alignments = new()
    {
        [TextAlign.Left] = TextAlignment.Left,
        [TextAlign.Center] = TextAlignment.Center,
        [TextAlign.Right] = TextAlignment.Right,
    };

    private readonly TextBox _box;
    private readonly EditorSession _session;
    private readonly Action _focusCanvas;
    private bool _filling;

    /// <summary>Initializes a new instance of the <see cref="EditBoxPresenter"/> class.</summary>
    /// <param name="box">The text box the words are typed in.</param>
    /// <param name="session">The session whose edit it shows.</param>
    /// <param name="focusCanvas">Gives the canvas the keyboard focus back once the edit is over.</param>
    public EditBoxPresenter(TextBox box, EditorSession session, Action focusCanvas)
    {
        _box = box;
        _session = session;
        _focusCanvas = focusCanvas;
        _box.TextChanged += (_, _) => Typed();
        _box.LostFocus += (_, _) => LostFocus();
        session.EditBoxChanged += (_, change) => Show(change);
    }

    private void Show(EditBoxChangedEventArgs change)
    {
        if (change.Box is not { } editBox)
        {
            Close();
            return;
        }

        Position(editBox);
        if (change.Opened)
        {
            Open(editBox);
        }
    }

    private void Open(EditBox editBox)
    {
        Paint(new SolidColorBrush(Ink.ToColor(editBox.TextColor)), new SolidColorBrush(editBox.Background is { } back ? Ink.ToColor(back) : Colors.Transparent));
        _filling = true;
        _box.Text = editBox.Text;
        _filling = false;
        _box.Visibility = Visibility.Visible;
        _box.UpdateLayout();
        Focus();
        _box.DispatcherQueue.TryEnqueue(Focus);
    }

    private void Close()
    {
        var hadFocus = _box.FocusState != FocusState.Unfocused;
        _box.Visibility = Visibility.Collapsed;
        if (hadFocus)
        {
            _focusCanvas();
        }
    }

    private void Paint(Brush foreground, Brush background)
    {
        foreach (var key in _foregroundKeys)
        {
            _box.Resources[key] = foreground;
        }

        foreach (var key in _backgroundKeys)
        {
            _box.Resources[key] = background;
        }

        _box.Foreground = foreground;
        _box.Background = background;
    }

    private void Position(EditBox editBox)
    {
        var onScreen = editBox.OnScreen(_session.Viewport.View);
        _box.Margin = new Thickness(onScreen.Box.X, onScreen.Box.Y, 0, 0);
        _box.Width = onScreen.Box.Width;
        _box.Height = onScreen.Box.Height;
        _box.FontSize = onScreen.FontSize;
        _box.Padding = new Thickness(onScreen.Padding);
        _box.TextWrapping = _wrappings[editBox.Wraps];
        _box.FontWeight = _weights[editBox.Style.Bold];
        _box.FontStyle = _slants[editBox.Style.Italic];
        _box.TextAlignment = _alignments[editBox.Style.Align];
        _box.RenderTransformOrigin = new Windows.Foundation.Point(editBox.Pivot.X, editBox.Pivot.Y);
        _box.RenderTransform = new RotateTransform { Angle = editBox.Angle * DegreesPerRadian };
    }

    private void Focus()
    {
        if (_session.TextEdit.IsOpen)
        {
            _box.Focus(FocusState.Programmatic);
            _box.SelectionStart = _box.Text.Length;
        }
    }

    private void Typed()
    {
        if (_filling == false)
        {
            _session.TextEdit.Type(_box.Text);
        }
    }

    private void LostFocus()
    {
        if (_session.TextEdit.FocusLost())
        {
            _box.DispatcherQueue.TryEnqueue(Focus);
        }
    }
}
