using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects.Styles;

namespace LocalWhiteboard.Domain.Objects;

/// <summary>A note: a coloured rectangle with wrapped words written inside it, clipped to its edges.</summary>
public sealed class NoteObject : BoardObject
{
    /// <summary>How far the words are kept from the edges of the box.</summary>
    public const float Padding = 12f;

    /// <summary>The smallest width or height a note may have.</summary>
    public const float MinSize = 40f;

    private readonly Bounds _frame;
    private readonly float _angle;

    /// <summary>Initializes a new instance of the <see cref="NoteObject"/> class.</summary>
    /// <param name="text">Its words.</param>
    /// <param name="frame">Its frame.</param>
    /// <param name="appearance">How it looks.</param>
    /// <param name="id">The id to keep, or null for a new one.</param>
    /// <param name="angle">How far it is rotated about the middle of its frame.</param>
    public NoteObject(string text, Bounds frame, NoteAppearance appearance, Guid? id = null, float angle = 0f)
        : base(id)
    {
        ArgumentNullException.ThrowIfNull(text);
        Text = text;
        _frame = frame;
        Appearance = appearance;
        _angle = GeometryMath.NormalizeAngle(angle);
    }

    /// <summary>Gets its words.</summary>
    public string Text { get; }

    /// <summary>Gets how it looks.</summary>
    public NoteAppearance Appearance { get; }

    /// <summary>Gets its fill colour; the words are always dark.</summary>
    public Rgb Color => Appearance.Color;

    /// <summary>Gets the font size of its words.</summary>
    public float FontSize => Appearance.FontSize;

    /// <summary>Gets how its words are set.</summary>
    public TextStyle Style => Appearance.Style;

    /// <inheritdoc/>
    public override TextStyle? TextStyle => Style;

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
        new NoteObject(Text, BoxMath.Apply(transform, _frame, _angle, MinSize), Appearance, newId ?? Id, _angle);

    /// <summary>A copy with another fill colour. A note's colour is not its <see cref="BoardObject.PrimaryColor"/>: it has its own colour group.</summary>
    /// <param name="color">The new fill colour.</param>
    /// <returns>The copy.</returns>
    public override BoardObject WithColor(Rgb color) => new NoteObject(Text, _frame, Appearance with { Color = color }, Id, _angle);

    /// <summary>A copy with the note font size the size slider gives.</summary>
    /// <param name="sliderValue">The size slider's value.</param>
    /// <returns>The copy.</returns>
    public override BoardObject WithStrokeWidth(float sliderValue) =>
        new NoteObject(Text, _frame, Appearance with { FontSize = StrokeStyle.NoteFontSize(sliderValue) }, Id, _angle);

    /// <summary>A copy whose words are set another way; the frame stays exactly as it was.</summary>
    /// <param name="style">The new style.</param>
    /// <returns>The copy.</returns>
    public override BoardObject WithTextStyle(TextStyle style) => new NoteObject(Text, _frame, Appearance with { Style = style }, Id, _angle);

    /// <summary>A copy with other words.</summary>
    /// <param name="text">The new words.</param>
    /// <returns>The copy.</returns>
    public NoteObject WithText(string text) => new(text, _frame, Appearance, Id, _angle);

    /// <inheritdoc/>
    protected override BoardObject Placed((float X, float Y) shift, float angle) =>
        new NoteObject(Text, _frame with { X = _frame.X + shift.X, Y = _frame.Y + shift.Y }, Appearance, Id, angle);

    /// <inheritdoc/>
    protected override BoardObject Reframed((float X, float Y) middle, (float Width, float Height) size, KeptDimension kept) =>
        new NoteObject(Text, BoxMath.Around(middle, size), Appearance, Id, _angle);
}
