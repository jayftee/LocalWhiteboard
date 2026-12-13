using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects.Styles;

namespace LocalWhiteboard.Domain.Objects;

/// <summary>
/// Freehand ink. Its points are kept in its own frame and are never changed after construction, so every copy that leaves
/// them alone shares the same array, which the renderer caches its smoothed path against.
/// </summary>
public sealed class StrokeObject : BoardObject
{
    private readonly PenPoint[] _points;
    private readonly Bounds _frame;
    private readonly Bounds _bounds;
    private readonly float _angle;

    /// <summary>Initializes a new instance of the <see cref="StrokeObject"/> class.</summary>
    /// <param name="appearance">How it looks.</param>
    /// <param name="points">The pen points in its own frame; the stroke keeps this array and never changes it.</param>
    /// <param name="id">The id to keep, or null for a new one.</param>
    /// <param name="angle">How far it is rotated about the middle of its frame.</param>
    public StrokeObject(StrokeAppearance appearance, PenPoint[] points, Guid? id = null, float angle = 0f)
        : base(id)
    {
        ArgumentNullException.ThrowIfNull(points);
        Appearance = appearance;
        _points = points;
        _angle = GeometryMath.NormalizeAngle(angle);
        _frame = FrameOf(points);
        _bounds = points.Length == 0 ? default : base.Bounds;
    }

    /// <summary>Gets how the stroke looks.</summary>
    public StrokeAppearance Appearance { get; }

    /// <summary>Gets the ink tool it was drawn with.</summary>
    public StrokeTool Tool => Appearance.Tool;

    /// <summary>Gets its colour.</summary>
    public Rgb Color => Appearance.Color;

    /// <summary>Gets its line width.</summary>
    public float Width => Appearance.Width;

    /// <summary>Gets a value indicating whether the line width follows each point's pressure.</summary>
    public bool PressureSensitive => Appearance.PressureSensitive;

    /// <summary>Gets how opaque its tool's ink is.</summary>
    public float Alpha => StrokeStyle.Alpha(Tool);

    /// <summary>Gets the pen points in the stroke's own frame. They are where it appears only while it is upright; see <see cref="WorldPoints"/>.</summary>
    public IReadOnlyList<PenPoint> Points => _points;

    /// <inheritdoc/>
    public override Bounds Frame => _frame;

    /// <inheritdoc/>
    public override float Angle => _angle;

    /// <inheritdoc/>
    public override float Reach => Width / 2;

    /// <inheritdoc/>
    public override Bounds Bounds => _bounds;

    /// <inheritdoc/>
    public override Rgb? PrimaryColor => Color;

    /// <summary>Gets no anchors: nothing attaches to ink.</summary>
    public override IReadOnlyList<Anchor> Anchors => [];

    /// <inheritdoc/>
    protected override bool KeepsFlatness => true;

    /// <summary>The pen points where they appear on the board: the stored points rotated about the middle of the frame.</summary>
    /// <returns>The points; the stored points themselves when the stroke is upright.</returns>
    public IReadOnlyList<PenPoint> WorldPoints()
    {
        if (_angle == 0f)
        {
            return _points;
        }

        var middle = Middle;
        var rotatedPoints = new PenPoint[_points.Length];
        for (var index = 0; index < rotatedPoints.Length; index++)
        {
            var point = _points[index];
            var (pointX, pointY) = GeometryMath.Rotate((point.X, point.Y), middle, _angle);
            rotatedPoints[index] = new PenPoint(pointX, pointY, point.Pressure);
        }

        return rotatedPoints;
    }

    /// <summary>Whether a lasso reaches the stroke: any of its points is inside the loop.</summary>
    /// <param name="lassoPoints">The loop's points in order.</param>
    /// <returns>True when the lasso picks the stroke.</returns>
    public override bool IsCaughtBy(IReadOnlyList<(float X, float Y)> lassoPoints) =>
        WorldPoints().Any(point => GeometryMath.PointInPolygon((point.X, point.Y), lassoPoints));

    /// <inheritdoc/>
    public override bool HitTest((float X, float Y) point, float tolerance)
    {
        var bounds = _bounds;
        if (point.X < bounds.X - tolerance || point.X > bounds.Right + tolerance || point.Y < bounds.Y - tolerance || point.Y > bounds.Bottom + tolerance)
        {
            return false;
        }

        if (_angle != 0f)
        {
            point = GeometryMath.Rotate(point, Middle, -_angle);
        }

        var radius = (Width / 2) + tolerance;
        if (_points.Length == 1)
        {
            return GeometryMath.Hypot(point.X - _points[0].X, point.Y - _points[0].Y) <= radius;
        }

        for (var index = 1; index < _points.Length; index++)
        {
            if (GeometryMath.DistanceToSegment(point, (_points[index - 1].X, _points[index - 1].Y), (_points[index].X, _points[index].Y)) <= radius)
            {
                return true;
            }
        }

        return false;
    }

    /// <inheritdoc/>
    public override BoardObject Transformed(Affine transform, Guid? newId = null)
    {
        var movedPoints = new PenPoint[_points.Length];
        if (_angle == 0f)
        {
            for (var index = 0; index < movedPoints.Length; index++)
            {
                movedPoints[index] = new PenPoint(transform.MapX(_points[index].X), transform.MapY(_points[index].Y), _points[index].Pressure);
            }
        }
        else
        {
            var (middleX, middleY) = Middle;
            float newX = transform.MapX(middleX), newY = transform.MapY(middleY), scale = (transform.ScaleX + transform.ScaleY) / 2;
            for (var index = 0; index < movedPoints.Length; index++)
            {
                var point = _points[index];
                movedPoints[index] = new PenPoint(newX + ((point.X - middleX) * scale), newY + ((point.Y - middleY) * scale), point.Pressure);
            }
        }

        return new StrokeObject(Appearance, movedPoints, newId ?? Id, _angle);
    }

    /// <inheritdoc/>
    public override BoardObject WithColor(Rgb color) => new StrokeObject(Appearance with { Color = color }, _points, Id, _angle);

    /// <inheritdoc/>
    public override BoardObject WithStrokeWidth(float sliderValue) =>
        new StrokeObject(Appearance with { Width = sliderValue * StrokeStyle.Multiplier(Tool) }, _points, Id, _angle);

    /// <inheritdoc/>
    protected override BoardObject Placed((float X, float Y) shift, float angle)
    {
        if (shift.X == 0f && shift.Y == 0f)
        {
            return new StrokeObject(Appearance, _points, Id, angle);
        }

        var shiftedPoints = new PenPoint[_points.Length];
        for (var index = 0; index < shiftedPoints.Length; index++)
        {
            shiftedPoints[index] = new PenPoint(_points[index].X + shift.X, _points[index].Y + shift.Y, _points[index].Pressure);
        }

        return new StrokeObject(Appearance, shiftedPoints, Id, angle);
    }

    /// <inheritdoc/>
    protected override BoardObject Reframed((float X, float Y) middle, (float Width, float Height) size, KeptDimension kept)
    {
        var (oldX, oldY) = Middle;
        float scaleX = _frame.Width > 0 ? size.Width / _frame.Width : 1f, scaleY = _frame.Height > 0 ? size.Height / _frame.Height : 1f;
        var scaledPoints = new PenPoint[_points.Length];
        for (var index = 0; index < scaledPoints.Length; index++)
        {
            var point = _points[index];
            scaledPoints[index] = new PenPoint(middle.X + ((point.X - oldX) * scaleX), middle.Y + ((point.Y - oldY) * scaleY), point.Pressure);
        }

        return new StrokeObject(Appearance, scaledPoints, Id, _angle);
    }

    private static Bounds FrameOf(PenPoint[] points)
    {
        if (points.Length == 0)
        {
            return default;
        }

        float left = float.MaxValue, top = float.MaxValue, right = float.MinValue, bottom = float.MinValue;
        foreach (var point in points)
        {
            left = MathF.Min(left, point.X);
            top = MathF.Min(top, point.Y);
            right = MathF.Max(right, point.X);
            bottom = MathF.Max(bottom, point.Y);
        }

        return new Bounds(left, top, right - left, bottom - top);
    }
}
