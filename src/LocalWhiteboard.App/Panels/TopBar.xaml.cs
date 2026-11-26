using LocalWhiteboard.Editor.Properties;
using LocalWhiteboard.Editor.Session;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace LocalWhiteboard.App.Panels;

/// <summary>The top bar: files, history, the board's look and the view.</summary>
public sealed partial class TopBar : UserControl
{
    private static readonly Dictionary<bool, double> _iconOpacities = new() { [true] = 1, [false] = 0.3 };
    private readonly Dictionary<string, (UIElement Icon, ToggleButton MenuRow)> _backgroundChoices;
    private EditorSession? _session;
    private Action _focusCanvas = () => { };
    private Action _showAbout = () => { };

    /// <summary>Initializes a new instance of the <see cref="TopBar"/> class.</summary>
    public TopBar()
    {
        InitializeComponent();
        _backgroundChoices = new(StringComparer.Ordinal)
        {
            [Backgrounds.Dots] = (BgIconDots, BgItemDots),
            [Backgrounds.Grid] = (BgIconGrid, BgItemGrid),
            [Backgrounds.Lines] = (BgIconLines, BgItemLines),
            [Backgrounds.None] = (BgIconPlain, BgItemPlain),
        };
    }

    private EditorSession Session => _session ?? throw new InvalidOperationException("The top bar is not attached to a session.");

    /// <summary>Sends the bar's buttons to a session.</summary>
    /// <param name="session">The session.</param>
    /// <param name="focusCanvas">Gives the canvas the keyboard focus back after a click.</param>
    /// <param name="showAbout">Shows the About box.</param>
    public void Attach(EditorSession session, Action focusCanvas, Action showAbout)
    {
        _session = session;
        _focusCanvas = focusCanvas;
        _showAbout = showAbout;
    }

    /// <summary>Shows what the panel state says.</summary>
    /// <param name="state">The panel state.</param>
    public void Apply(PanelState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        BtnUndo.IsEnabled = state.CanUndo;
        BtnRedo.IsEnabled = state.CanRedo;
        UndoIcon.Opacity = _iconOpacities[state.CanUndo];
        RedoIcon.Opacity = _iconOpacities[state.CanRedo];
        SnapToggle.IsChecked = state.SnapChecked;
        DarkToggle.IsChecked = state.DarkChecked;
        ZoomLabel.Content = $"{state.ZoomPercent}%";
        foreach (var (name, (icon, menuRow)) in _backgroundChoices)
        {
            icon.Visibility = Shown.Visibilities[name == state.Background];
            menuRow.IsChecked = name == state.Background;
        }
    }

    private void Then(Action command)
    {
        command();
        _focusCanvas();
    }

    private void New_Click(object sender, RoutedEventArgs args) => _ = Session.Document.NewAsync();

    private void Open_Click(object sender, RoutedEventArgs args) => _ = Session.Document.OpenAsync();

    private void Save_Click(object sender, RoutedEventArgs args) => _ = Session.Document.SaveAsync();

    private void ExportPng_Click(object sender, RoutedEventArgs args) => _ = Session.Document.ExportPngAsync();

    private void CopyPicture_Click(object sender, RoutedEventArgs args) => Then(() => _ = Session.Clipboard.CopyAsPictureAsync());

    private void Undo_Click(object sender, RoutedEventArgs args) => Then(Session.Undo);

    private void Redo_Click(object sender, RoutedEventArgs args) => Then(Session.Redo);

    private void Background_Pick(object sender, RoutedEventArgs args)
    {
        BackgroundFlyout.Hide();
        Session.SetBackground((string)((FrameworkElement)sender).Tag);
    }

    private void Snap_Click(object sender, RoutedEventArgs args) => Session.ToggleSnap();

    private void Dark_Click(object sender, RoutedEventArgs args) => Session.ToggleDark();

    private void ZoomOut_Click(object sender, RoutedEventArgs args) => Then(Session.Viewport.ZoomOut);

    private void ResetZoom_Click(object sender, RoutedEventArgs args) => Then(Session.ResetZoom);

    private void ZoomIn_Click(object sender, RoutedEventArgs args) => Then(Session.Viewport.ZoomIn);

    private void Fit_Click(object sender, RoutedEventArgs args) => Then(Session.FitToContent);

    private void About_Click(object sender, RoutedEventArgs args) => Then(_showAbout);
}
