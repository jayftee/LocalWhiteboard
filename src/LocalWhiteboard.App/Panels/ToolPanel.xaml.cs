using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Editor.Properties;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Tools;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace LocalWhiteboard.App.Panels;

/// <summary>The left panel: the tools, the ruler, and the shape kinds, which are always shown.</summary>
public sealed partial class ToolPanel : UserControl
{
    private static readonly (ShapeKind Kind, string Glyph, string Name)[] _shapeChoices =
    [
        (ShapeKind.Rectangle, "▭", "Rectangle"), (ShapeKind.Ellipse, "◯", "Ellipse"),
        (ShapeKind.Triangle, "△", "Triangle"), (ShapeKind.Diamond, "◇", "Diamond"),
        (ShapeKind.Line, "╱", "Line"), (ShapeKind.Arrow, "➚", "Arrow"),
        (ShapeKind.MultiLine, "┌┘", "Multi-line"), (ShapeKind.MultiArrow, "↱", "Multi-arrow"),
    ];

    private readonly Dictionary<ToggleButton, ITool> _toolButtons;
    private readonly Dictionary<ShapeKind, ToggleButton> _shapeButtons = [];
    private EditorSession? _session;
    private Action _focusCanvas = () => { };

    /// <summary>Initializes a new instance of the <see cref="ToolPanel"/> class.</summary>
    public ToolPanel()
    {
        InitializeComponent();
        _toolButtons = new()
        {
            [BtnSelect] = SelectTool.Instance,
            [BtnLasso] = LassoTool.Instance,
            [BtnHand] = PanTool.Instance,
            [BtnPen] = InkTool.Pen,
            [BtnPencil] = InkTool.Pencil,
            [BtnHighlighter] = InkTool.Highlighter,
            [BtnEraser] = EraserTool.Instance,
            [BtnText] = TextTool.Instance,
            [BtnNote] = NoteTool.Instance,
            [BtnImage] = ImageTool.Instance,
            [BtnShape] = ShapeTool.Instance,
        };
        foreach (var (kind, glyph, name) in _shapeChoices)
        {
            ShapeKinds.Children.Add(_shapeButtons[kind] = ShapeButton(kind, glyph, name));
        }
    }

    private EditorSession Session => _session ?? throw new InvalidOperationException("The tool panel is not attached to a session.");

    /// <summary>Sends the panel's buttons to a session.</summary>
    /// <param name="session">The session.</param>
    /// <param name="focusCanvas">Gives the canvas the keyboard focus back after a click.</param>
    public void Attach(EditorSession session, Action focusCanvas)
    {
        _session = session;
        _focusCanvas = focusCanvas;
    }

    /// <summary>Checks the active tool, the ruler and the Shape tool's kind.</summary>
    /// <param name="state">The panel state.</param>
    public void Apply(PanelState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        foreach (var (button, tool) in _toolButtons)
        {
            button.IsChecked = tool == state.Tool;
        }

        foreach (var (kind, button) in _shapeButtons)
        {
            button.IsChecked = kind == state.CheckedShapeKind;
        }

        BtnRuler.IsChecked = state.RulerChecked;
    }

    private ToggleButton ShapeButton(ShapeKind kind, string glyph, string name)
    {
        var button = new ToggleButton
        {
            Content = new TextBlock { Text = glyph, FontSize = 15 },
            MinWidth = 0,
            MinHeight = 0,
            Width = 25,
            Height = 28,
            Padding = new Thickness(0),
            IsTabStop = false,
        };
        ToolTipService.SetToolTip(button, name);
        AutomationProperties.SetName(button, name);
        button.Click += (_, _) => Then(() => Session.PanelCommands.SetShapeKind(kind));
        return button;
    }

    private void Then(Action command)
    {
        command();
        _focusCanvas();
    }

    private void Tool_Click(object sender, RoutedEventArgs args) => Then(() => Session.SetTool(_toolButtons[(ToggleButton)sender]));

    private void Ruler_Click(object sender, RoutedEventArgs args) => Then(Session.ToggleRuler);
}
