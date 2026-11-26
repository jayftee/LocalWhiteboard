using LocalWhiteboard.Domain.Geometry;

namespace LocalWhiteboard.Domain.Objects;

/// <summary>A picture. Its bytes are an asset kept by the board, found by <see cref="AssetId"/>.</summary>
public sealed class PictureObject : BoardObject
{
    /// <summary>The smallest width or height a picture may have.</summary>
    public const float MinSize = 20f;

    private readonly Bounds _frame;
    private readonly float _angle;

    /// <summary>Initializes a new instance of the <see cref="PictureObject"/> class.</summary>
    /// <param name="assetId">The id of the asset that holds its bytes.</param>
    /// <param name="frame">Its frame.</param>
    /// <param name="id">The id to keep, or null for a new one.</param>
    /// <param name="angle">How far it is rotated about the middle of its frame.</param>
    public PictureObject(string assetId, Bounds frame, Guid? id = null, float angle = 0f)
        : base(id)
    {
        ArgumentNullException.ThrowIfNull(assetId);
        AssetId = assetId;
        _frame = frame;
        _angle = GeometryMath.NormalizeAngle(angle);
    }

    /// <summary>Gets the id of the asset that holds its bytes.</summary>
    public string AssetId { get; }

    /// <inheritdoc/>
    public override Bounds Frame => _frame;

    /// <inheritdoc/>
    public override float Angle => _angle;

    /// <inheritdoc/>
    protected override float MinFrameSize => MinSize;

    /// <inheritdoc/>
    public override bool HitTest((float X, float Y) point, float tolerance) => BoxMath.Hit(point, _frame, _angle, tolerance);

    /// <inheritdoc/>
    public override BoardObject Transformed(Affine transform, Guid? newId = null) =>
        new PictureObject(AssetId, BoxMath.Apply(transform, _frame, _angle, MinSize), newId ?? Id, _angle);

    /// <inheritdoc/>
    protected override BoardObject Placed((float X, float Y) shift, float angle) =>
        new PictureObject(AssetId, _frame with { X = _frame.X + shift.X, Y = _frame.Y + shift.Y }, Id, angle);

    /// <inheritdoc/>
    protected override BoardObject Reframed((float X, float Y) middle, (float Width, float Height) size, KeptDimension kept) =>
        new PictureObject(AssetId, BoxMath.Around(middle, size), Id, _angle);
}
