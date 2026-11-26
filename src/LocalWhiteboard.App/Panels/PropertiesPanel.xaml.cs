using System.Globalization;
using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Editor.Properties;
using LocalWhiteboard.Rendering.Drawing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace LocalWhiteboard.App.Panels;

/// <summary>The bottom panel: only the groups that apply to the tool or the selection, as the panel state says.</summary>
public sealed partial class PropertiesPanel : UserControl
{
    private const double SwatchSize = 26;
    private const double DimmedPalette = 0.4;
    private static readonly SolidColorBrush _activeRim = new(Color.FromArgb(255, 0x25, 0x63, 0xeb));
    private static readonly SolidColorBrush _rim = new(Color.FromArgb(70, 128, 128, 128));
    private PanelCommands? _commands;
    private Action _focusCanvas = () => { };
    private bool _applying;

    /// <summary>Initializes a new instance of the <see cref="PropertiesPanel"/> class.</summary>
    public PropertiesPanel()
    {
        InitializeComponent();
        AddSwatches(Swatches, Palettes.Main, color => Commands.SetColor(color));
        AddSwatches(NoteSwatches, Palettes.Note, color => Commands.SetNoteColor(color));
    }

    private PanelCommands Commands => _commands ?? throw new InvalidOperationException("The properties panel is not attached to a session.");

    /// <summary>Sends the panel's controls to the panel commands.</summary>
    /// <param name="commands">The panel commands.</param>
    /// <param name="focusCanvas">Gives the canvas the keyboard focus back after a click.</param>
    public void Attach(PanelCommands commands, Action focusCanvas)
    {
        _commands = commands;
        _focusCanvas = focusCanvas;
    }

    /// <summary>Shows the groups that apply, and what each is set to.</summary>
    /// <param name="state">The panel state.</param>
    public void Apply(PanelState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        GColor.Visibility = Shown.Visibilities[state.ShowsColor];
        GNote.Visibility = Shown.Visibilities[state.ShowsNoteColor];
        GWidth.Visibility = Shown.Visibilities[state.ShowsWidth];
        FillBox.Visibility = Shown.Visibilities[state.ShowsFill];
        GText.Visibility = Shown.Visibilities[state.ShowsText];
        Mark(Swatches, state.ActiveSwatch, state.PaletteDimmed ? DimmedPalette : 1);
        Mark(NoteSwatches, state.ActiveNoteSwatch, 1);
        FillBox.IsChecked = state.FillChecked;
        ShowWidth(state.Width);
        ShowTextStyle(state.TextStyle);
    }

    private static void Mark(Panel swatches, int? active, double opacity)
    {
        for (var index = 0; index < swatches.Children.Count; index++)
        {
            var swatch = (Button)swatches.Children[index];
            swatch.BorderBrush = index == active ? _activeRim : _rim;
            swatch.Opacity = opacity;
        }
    }

    private void AddSwatches(Panel swatches, IReadOnlyList<Rgb> palette, Action<Rgb> pick)
    {
        foreach (var color in palette)
        {
            var swatch = new Button
            {
                Width = SwatchSize,
                Height = SwatchSize,
                MinWidth = 0,
                Padding = new Thickness(0),
                CornerRadius = new CornerRadius(SwatchSize / 2),
                Background = new SolidColorBrush(Ink.ToColor(color)),
                BorderThickness = new Thickness(2),
                IsTabStop = false,
            };
            swatch.Click += (_, _) => Then(() => pick(color));
            swatches.Children.Add(swatch);
        }
    }

    private void ShowWidth(float width)
    {
        _applying = true;
        WidthSlider.Value = width;
        _applying = false;
        WidthValue.Text = ((int)Math.Round(width)).ToString(CultureInfo.CurrentCulture);
    }

    private void ShowTextStyle(TextStyle style)
    {
        BtnBold.IsChecked = style.Bold;
        BtnItalic.IsChecked = style.Italic;
        BtnUnderline.IsChecked = style.Underline;
        BtnAlignLeft.IsChecked = style.Align == TextAlign.Left;
        BtnAlignCenter.IsChecked = style.Align == TextAlign.Center;
        BtnAlignRight.IsChecked = style.Align == TextAlign.Right;
    }

    private void Then(Action command)
    {
        command();
        _focusCanvas();
    }

    private void Width_Changed(object sender, RangeBaseValueChangedEventArgs args)
    {
        if (_applying == false && _commands is { } commands)
        {
            commands.SetWidth((float)args.NewValue);
        }
    }

    private void Fill_Click(object sender, RoutedEventArgs args) => Then(FillBox.IsChecked == true ? Commands.Fill : Commands.ClearFill);

    private void Bold_Click(object sender, RoutedEventArgs args) => Commands.ToggleBold();

    private void Italic_Click(object sender, RoutedEventArgs args) => Commands.ToggleItalic();

    private void Underline_Click(object sender, RoutedEventArgs args) => Commands.ToggleUnderline();

    private void AlignLeft_Click(object sender, RoutedEventArgs args) => Commands.AlignText(TextAlign.Left);

    private void AlignCenter_Click(object sender, RoutedEventArgs args) => Commands.AlignText(TextAlign.Center);

    private void AlignRight_Click(object sender, RoutedEventArgs args) => Commands.AlignText(TextAlign.Right);
}
