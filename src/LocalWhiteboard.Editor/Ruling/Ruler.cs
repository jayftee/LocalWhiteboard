using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Editor.Gestures;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Ruling;

/// <summary>
/// The ruler: a bar laid over the board. Its body moves it, the round handle past its right end rotates it, and ink started
/// near a long edge draws a straight line along that edge. It is not part of the board, and it is never saved or exported.
/// </summary>
public sealed class Ruler
{
    /// <summary>How long the ruler is, on the board.</summary>
    public const float Length = 900f;

    /// <summary>Half how thick the ruler is, on the board.</summary>
    public const float HalfThickness = 34f;

    /// <summary>How far past the right end the middle of the rotation handle is, on the board.</summary>
    public const float HandleOffset = 20f;

    /// <summary>Half how long the ruler is, on the board.</summary>
    internal const float HalfLength = Length / 2;

    private const float HandleRadiusPixels = 13f;
    private const float EdgeOutsidePixels = 18f;
    private const float EdgeInsidePixels = 10f;
    private const float EndSlackPixels = 4f;

    private bool _placed;

    /// <summary>Gets a value indicating whether the ruler shows and takes presses.</summary>
    public bool IsOn { get; private set; }

    /// <summary>Gets the middle of the ruler, on the board.</summary>
    public (float X, float Y) Middle { get; internal set; }

    /// <summary>Gets how far the ruler is rotated, in radians.</summary>
    public float Angle { get; internal set; }

    /// <summary>Gets the middle of the rotation handle, on the board.</summary>
    public (float X, float Y) HandleMiddle => AtLocal(HalfLength + HandleOffset, 0f);

    /// <summary>Turns the ruler on or off. The first time it turns on, it is placed upright at the given point.</summary>
    /// <param name="viewMiddle">The middle of the view, on the board.</param>
    internal void Toggle((float X, float Y) viewMiddle)
    {
        IsOn ^= true;
        if (IsOn && _placed == false)
        {
            Middle = viewMiddle;
            Angle = 0f;
            _placed = true;
        }
    }

    /// <summary>
    /// The gesture for a press the ruler claims, or null. The handle rotates it; with an ink tool, the strip along a long edge
    /// draws a straight line; and the body moves it.
    /// </summary>
    /// <param name="session">The session the press happened in.</param>
    /// <param name="input">The press.</param>
    /// <param name="tool">The tool the press would otherwise go to.</param>
    /// <returns>The ruler's gesture, or null when the press is not the ruler's.</returns>
    internal IGesture? Claim(EditorSession session, PointerInput input, ITool tool)
    {
        var point = session.Viewport.ToBoard(input.Position);
        var zoom = session.Viewport.View.Scale;
        return PartAt(point, zoom, tool) switch
        {
            RulerHit.Handle => new RulerRotateGesture(session, this),
            RulerHit.Edge => new RuledStrokeGesture(session, ((InkTool)tool).Kind, EdgeNear(point), input),
            RulerHit.Body => new RulerMoveGesture(session, this, point),
            _ => null,
        };
    }

    /// <summary>What part of the ruler a press at a point would hit, for a tool. Only an ink tool uses the edge strip.</summary>
    /// <param name="point">The point on the board.</param>
    /// <param name="zoom">The view's scale.</param>
    /// <param name="tool">The tool the press would otherwise go to.</param>
    /// <returns>The part hit.</returns>
    internal RulerHit PartAt((float X, float Y) point, float zoom, ITool tool)
    {
        if (IsOn == false || tool is PanTool or EraserTool)
        {
            return RulerHit.None;
        }

        var (along, across) = ToLocal(point);
        if (GeometryMath.Hypot(along - (HalfLength + HandleOffset), across) <= HandleRadiusPixels / zoom)
        {
            return RulerHit.Handle;
        }

        var pastTheEdge = MathF.Abs(across) - HalfThickness;
        if (tool is InkTool && MathF.Abs(along) <= HalfLength + (EndSlackPixels / zoom)
            && pastTheEdge >= -EdgeInsidePixels / zoom && pastTheEdge <= EdgeOutsidePixels / zoom)
        {
            return RulerHit.Edge;
        }

        return MathF.Abs(along) <= HalfLength && MathF.Abs(across) <= HalfThickness ? RulerHit.Body : RulerHit.None;
    }

    /// <summary>A point in the ruler's own frame: along it from its middle, and across it.</summary>
    /// <param name="point">The point on the board.</param>
    /// <returns>The distances along and across.</returns>
    internal (float Along, float Across) ToLocal((float X, float Y) point)
    {
        float offsetX = point.X - Middle.X, offsetY = point.Y - Middle.Y;
        float cos = MathF.Cos(Angle), sin = MathF.Sin(Angle);
        return ((offsetX * cos) + (offsetY * sin), (offsetY * cos) - (offsetX * sin));
    }

    /// <summary>A point given in the ruler's own frame, on the board.</summary>
    /// <param name="along">How far along it from its middle.</param>
    /// <param name="across">How far across it.</param>
    /// <returns>The point on the board.</returns>
    internal (float X, float Y) AtLocal(float along, float across)
    {
        float cos = MathF.Cos(Angle), sin = MathF.Sin(Angle);
        return (Middle.X + (along * cos) - (across * sin), Middle.Y + (along * sin) + (across * cos));
    }

    private RulerEdge EdgeNear((float X, float Y) point)
    {
        var across = ToLocal(point).Across < 0 ? -HalfThickness : HalfThickness;
        return new RulerEdge(AtLocal(0f, across), (MathF.Cos(Angle), MathF.Sin(Angle)));
    }
}
