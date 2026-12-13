using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>
/// Dragging one node of the selected multi-line, an end included; every other node stays. Shift holds a node between two
/// segments to a right angle, and an end node's segment to a multiple of 15°.
/// </summary>
internal sealed class NodeGesture : HandleDragGesture
{
    private readonly MultiLineObject _original;
    private readonly int _node;

    /// <summary>Initializes a new instance of the <see cref="NodeGesture"/> class.</summary>
    /// <param name="session">The session whose only selected object is a multi-line.</param>
    /// <param name="original">That multi-line.</param>
    /// <param name="node">The node whose handle was pressed.</param>
    /// <param name="press">Where the press was, on the board.</param>
    public NodeGesture(EditorSession session, MultiLineObject original, int node, (float X, float Y) press)
        : base(session, original, EndAt(original, node), original.Nodes[node], press)
    {
        _original = original;
        _node = node;
    }

    /// <inheritdoc/>
    protected override LinkObject MovedTo((float X, float Y) place, Modifiers modifiers) =>
        _original.WithNodeMoved(_node, modifiers.HasFlag(Modifiers.Shift) && IsBeyondASlip(place) ? Constrained(place) : place);

    /// <inheritdoc/>
    protected override float LengthOf(LinkObject moved) => ((MultiLineObject)moved).PathLength;

    private static LineEnd? EndAt(MultiLineObject multiLine, int node)
    {
        if (multiLine.IsBetweenEnds(node))
        {
            return null;
        }

        return node == 0 ? LineEnd.Start : LineEnd.End;
    }

    private bool IsBeyondASlip((float X, float Y) place)
    {
        var (originX, originY) = _original.Nodes[_node];
        return IsLongEnough(GeometryMath.Hypot(place.X - originX, place.Y - originY));
    }

    private (float X, float Y) Constrained((float X, float Y) place)
    {
        var nodes = _original.Nodes;
        if (_node == 0)
        {
            return AngleConstraint.Apply(nodes[1], place);
        }

        return _node == nodes.Count - 1
            ? AngleConstraint.Apply(nodes[^2], place)
            : AngleConstraint.RightAngle(nodes[_node - 1], nodes[_node + 1], place);
    }
}
