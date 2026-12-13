using LocalWhiteboard.Domain.Transform;
using LocalWhiteboard.Editor.Properties;
using LocalWhiteboard.Editor.Selection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace LocalWhiteboard.App.Panels;

/// <summary>The right panel: what can be done to the selection. It shows only while something is selected.</summary>
public sealed partial class ActionsPanel : UserControl
{
    private static readonly Dictionary<bool, double> _iconOpacities = new() { [true] = 1, [false] = 0.3 };

    private SelectionCommands? _commands;
    private Action _focusCanvas = () => { };

    /// <summary>Initializes a new instance of the <see cref="ActionsPanel"/> class.</summary>
    public ActionsPanel() => InitializeComponent();

    private SelectionCommands Commands => _commands ?? throw new InvalidOperationException("The actions panel is not attached to a session.");

    /// <summary>Sends the panel's buttons to the selection commands.</summary>
    /// <param name="commands">The selection commands.</param>
    /// <param name="focusCanvas">Gives the canvas the keyboard focus back after a click.</param>
    public void Attach(SelectionCommands commands, Action focusCanvas)
    {
        _commands = commands;
        _focusCanvas = focusCanvas;
    }

    /// <summary>Enables the Turn buttons, Group, Ungroup and the Align and Distribute menus only when each can act.</summary>
    /// <param name="state">The panel state.</param>
    public void Apply(PanelState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        BtnTurnLeft.IsEnabled = BtnTurnRight.IsEnabled = state.CanRotate;
        TurnLeftIcon.Opacity = TurnRightIcon.Opacity = _iconOpacities[state.CanRotate];
        BtnGroup.IsEnabled = state.CanGroup;
        GroupIcon.Opacity = _iconOpacities[state.CanGroup];
        BtnUngroup.IsEnabled = state.CanUngroup;
        UngroupIcon.Opacity = _iconOpacities[state.CanUngroup];
        BtnAlign.IsEnabled = state.CanAlign;
        AlignIcon.Opacity = _iconOpacities[state.CanAlign];
        BtnDistribute.IsEnabled = state.CanDistribute;
        DistributeIcon.Opacity = _iconOpacities[state.CanDistribute];
    }

    private void Then(Action command)
    {
        command();
        _focusCanvas();
    }

    private void Duplicate_Click(object sender, RoutedEventArgs args) => Then(Commands.Duplicate);

    private void RotateLeft_Click(object sender, RoutedEventArgs args) => Then(Commands.RotateLeft);

    private void RotateRight_Click(object sender, RoutedEventArgs args) => Then(Commands.RotateRight);

    private void Front_Click(object sender, RoutedEventArgs args) => Then(Commands.BringToFront);

    private void Forward_Click(object sender, RoutedEventArgs args) => Then(Commands.BringForward);

    private void Backward_Click(object sender, RoutedEventArgs args) => Then(Commands.SendBackward);

    private void Back_Click(object sender, RoutedEventArgs args) => Then(Commands.SendToBack);

    private void Delete_Click(object sender, RoutedEventArgs args) => Then(Commands.Delete);

    private void Group_Click(object sender, RoutedEventArgs args) => Then(Commands.Group);

    private void Ungroup_Click(object sender, RoutedEventArgs args) => Then(Commands.Ungroup);

    private void AlignLeft_Click(object sender, RoutedEventArgs args) => Then(() => Commands.Align(AlignEdge.Left));

    private void AlignCenter_Click(object sender, RoutedEventArgs args) => Then(() => Commands.Align(AlignEdge.Center));

    private void AlignRight_Click(object sender, RoutedEventArgs args) => Then(() => Commands.Align(AlignEdge.Right));

    private void AlignTop_Click(object sender, RoutedEventArgs args) => Then(() => Commands.Align(AlignEdge.Top));

    private void AlignMiddle_Click(object sender, RoutedEventArgs args) => Then(() => Commands.Align(AlignEdge.Middle));

    private void AlignBottom_Click(object sender, RoutedEventArgs args) => Then(() => Commands.Align(AlignEdge.Bottom));

    private void DistributeHorizontally_Click(object sender, RoutedEventArgs args) => Then(() => Commands.Distribute(DistributeDirection.Horizontal));

    private void DistributeVertically_Click(object sender, RoutedEventArgs args) => Then(() => Commands.Distribute(DistributeDirection.Vertical));
}
