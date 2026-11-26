using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;

namespace LocalWhiteboard.Domain.Tests.Support;

/// <summary>An object that, like text, cannot take any size: a resize rounds its frame up to whole tens.</summary>
internal sealed class WholeTensBox : BoardObject
{
    private readonly Bounds _frame;
    private readonly float _angle;

    public WholeTensBox(Bounds frame, float angle = 0f)
        : base(null)
    {
        _frame = frame;
        _angle = angle;
    }

    private WholeTensBox(Bounds frame, float angle, Guid id)
        : base(id)
    {
        _frame = frame;
        _angle = angle;
    }

    public override Bounds Frame => _frame;

    public override float Angle => _angle;

    public override bool HitTest((float X, float Y) point, float tolerance) => false;

    public override BoardObject Transformed(Affine transform, Guid? newId = null) =>
        new WholeTensBox(_frame with { X = transform.MapX(_frame.X), Y = transform.MapY(_frame.Y) }, _angle, newId ?? Id);

    protected override BoardObject Placed((float X, float Y) shift, float angle) =>
        new WholeTensBox(_frame with { X = _frame.X + shift.X, Y = _frame.Y + shift.Y }, angle, Id);

    protected override BoardObject Reframed((float X, float Y) middle, (float Width, float Height) size, KeptDimension kept)
    {
        var width = MathF.Ceiling(size.Width / 10) * 10;
        var height = MathF.Ceiling(size.Height / 10) * 10;
        return new WholeTensBox(new Bounds(middle.X - (width / 2), middle.Y - (height / 2), width, height), _angle, Id);
    }
}
