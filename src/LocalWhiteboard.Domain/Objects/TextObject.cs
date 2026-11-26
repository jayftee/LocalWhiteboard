using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Text;

namespace LocalWhiteboard.Domain.Objects;

/// <summary>
/// Free text: words at a position with no box drawn around them. Its frame is measured by the measurer it was made with,
/// which every copy keeps (ADR 0003). Without a wrap width it is one unwrapped block as wide as it needs; with one, it is
/// exactly that wide, with the words flowing onto as many lines as they need.
/// </summary>
public sealed class TextObject : BoardObject
{
    /// <summary>The narrowest a wrapped text may be made.</summary>
    public const float MinWrapWidth = 24f;

    private const float MinFontSize = 6f;

    private readonly ITextMeasurer _measurer;
    private readonly Lazy<(float Width, float Height)> _size;
    private readonly float _angle;

    /// <summary>Initializes a new instance of the <see cref="TextObject"/> class.</summary>
    /// <param name="block">Its words, top-left corner and wrap width. A wrap width that is not a positive number means unwrapped; a tiny one is raised to <see cref="MinWrapWidth"/>.</param>
    /// <param name="appearance">How it looks.</param>
    /// <param name="measurer">What measures its frame; every copy keeps it.</param>
    /// <param name="id">The id to keep, or null for a new one.</param>
    /// <param name="angle">How far it is rotated about the middle of its frame.</param>
    public TextObject(TextBlock block, TextAppearance appearance, ITextMeasurer measurer, Guid? id = null, float angle = 0f)
        : base(id)
    {
        ArgumentNullException.ThrowIfNull(block.Text, nameof(block));
        ArgumentNullException.ThrowIfNull(measurer);
        var wrapWidth = float.IsFinite(block.WrapWidth) && block.WrapWidth > 0f ? MathF.Max(MinWrapWidth, block.WrapWidth) : 0f;
        Block = block with { WrapWidth = wrapWidth };
        Appearance = appearance;
        _measurer = measurer;
        _angle = GeometryMath.NormalizeAngle(angle);
        _size = new Lazy<(float Width, float Height)>(() => measurer.Measure(Text, Size, WrapWidth, Style));
    }

    /// <summary>Gets its words, top-left corner and wrap width.</summary>
    public TextBlock Block { get; }

    /// <summary>Gets how it looks.</summary>
    public TextAppearance Appearance { get; }

    /// <summary>Gets its words.</summary>
    public string Text => Block.Text;

    /// <summary>Gets the left edge of its frame.</summary>
    public float X => Block.X;

    /// <summary>Gets the top edge of its frame.</summary>
    public float Y => Block.Y;

    /// <summary>Gets the width it wraps at, or 0 when it is one unwrapped block.</summary>
    public float WrapWidth => Block.WrapWidth;

    /// <summary>Gets a value indicating whether it wraps at a width.</summary>
    public bool IsWrapped => WrapWidth > 0f;

    /// <summary>Gets its font size.</summary>
    public float Size => Appearance.Size;

    /// <summary>Gets its colour.</summary>
    public Rgb Color => Appearance.Color;

    /// <summary>Gets how it is set.</summary>
    public TextStyle Style => Appearance.Style;

    /// <inheritdoc/>
    public override TextStyle? TextStyle => Style;

    /// <inheritdoc/>
    public override float Angle => _angle;

    /// <summary>Gets the frame: its top-left corner and its measured size.</summary>
    public override Bounds Frame => new(X, Y, _size.Value.Width, _size.Value.Height);

    /// <inheritdoc/>
    public override Rgb? PrimaryColor => Color;

    /// <summary>Gets a value indicating whether a handle can set its height, which is never: the font size and the number of lines set it.</summary>
    public override bool CanChangeHeight => false;

    /// <inheritdoc/>
    public override bool HitTest((float X, float Y) point, float tolerance) => BoxMath.Hit(point, Frame, _angle, tolerance);

    /// <summary>
    /// A moved or resized copy. Text only scales evenly, so the font size changes by the average of the two stretches, and a
    /// wrap width with it, so the lines break in the same places. Rotated text moves by its middle.
    /// </summary>
    /// <param name="transform">The move or resize.</param>
    /// <param name="newId">The id for an independent duplicate, or null to keep this object's id.</param>
    /// <returns>The copy.</returns>
    public override BoardObject Transformed(Affine transform, Guid? newId = null)
    {
        var size = MathF.Max(MinFontSize, Size * (transform.ScaleX + transform.ScaleY) / 2);
        var wrapWidth = IsWrapped ? WrapWidth * size / Size : 0f;
        var appearance = Appearance with { Size = size };
        if (_angle == 0f)
        {
            return new TextObject(new TextBlock(Text, transform.MapX(X), transform.MapY(Y), wrapWidth), appearance, _measurer, newId ?? Id);
        }

        var (middleX, middleY) = Middle;
        return new TextObject(Centred(Text, (transform.MapX(middleX), transform.MapY(middleY)), wrapWidth, appearance), appearance, _measurer, newId ?? Id, _angle);
    }

    /// <inheritdoc/>
    public override BoardObject WithColor(Rgb color) => new TextObject(Block, Appearance with { Color = color }, _measurer, Id, _angle);

    /// <summary>A copy at the text size the size slider gives, keeping its top-left corner where it is on the board.</summary>
    /// <param name="sliderValue">The size slider's value.</param>
    /// <returns>The copy.</returns>
    public override BoardObject WithStrokeWidth(float sliderValue) => Rebuilt(Text, Appearance with { Size = StrokeStyle.TextSize(sliderValue) });

    /// <summary>A copy set another way. Bold and italic change how wide the letters are; the top-left corner stays where it is on the board.</summary>
    /// <param name="style">The new style.</param>
    /// <returns>The copy.</returns>
    public override BoardObject WithTextStyle(TextStyle style) => Rebuilt(Text, Appearance with { Style = style });

    /// <summary>A copy with other words, keeping its top-left corner where it is on the board.</summary>
    /// <param name="text">The new words.</param>
    /// <returns>The copy.</returns>
    public TextObject WithText(string text) => Rebuilt(text, Appearance);

    /// <inheritdoc/>
    protected override BoardObject Placed((float X, float Y) shift, float angle) =>
        new TextObject(Block with { X = X + shift.X, Y = Y + shift.Y }, Appearance, _measurer, Id, angle);

    /// <summary>
    /// A copy whose frame is about the given middle and size. A left or right handle sets the wrap width and leaves the font
    /// alone, so the text reflows. Any other resize scales the font by the average of the two stretches (or by the one a top or
    /// bottom handle dragged), with the wrap width in proportion.
    /// </summary>
    /// <param name="middle">The middle of the new frame.</param>
    /// <param name="size">The size asked for.</param>
    /// <param name="kept">The dimension a side handle left alone.</param>
    /// <returns>The copy.</returns>
    protected override BoardObject Reframed((float X, float Y) middle, (float Width, float Height) size, KeptDimension kept)
    {
        if (kept == KeptDimension.Height)
        {
            var wrapWidth = MathF.Max(MinWrapWidth, size.Width);
            return new TextObject(Centred(Text, middle, wrapWidth, Appearance), Appearance, _measurer, Id, _angle);
        }

        var frame = Frame;
        float widthFactor = frame.Width > 0 ? size.Width / frame.Width : 1f, heightFactor = frame.Height > 0 ? size.Height / frame.Height : 1f;
        var scale = kept == KeptDimension.Width ? heightFactor : (widthFactor + heightFactor) / 2;
        var appearance = Appearance with { Size = MathF.Max(MinFontSize, Size * scale) };
        var scaledWrapWidth = IsWrapped ? WrapWidth * appearance.Size / Size : 0f;
        return new TextObject(Centred(Text, middle, scaledWrapWidth, appearance), appearance, _measurer, Id, _angle);
    }

    private TextObject Rebuilt(string text, TextAppearance appearance)
    {
        if (_angle == 0f)
        {
            return new TextObject(Block with { Text = text }, appearance, _measurer, Id);
        }

        var corner = GeometryMath.Rotate((X, Y), Middle, _angle);
        var (width, height) = _measurer.Measure(text, appearance.Size, WrapWidth, appearance.Style);
        var (toMiddleX, toMiddleY) = GeometryMath.Rotate((width / 2, height / 2), (0f, 0f), _angle);
        float middleX = corner.X + toMiddleX, middleY = corner.Y + toMiddleY;
        return new TextObject(new TextBlock(text, middleX - (width / 2), middleY - (height / 2), WrapWidth), appearance, _measurer, Id, _angle);
    }

    private TextBlock Centred(string text, (float X, float Y) middle, float wrapWidth, TextAppearance appearance)
    {
        var (width, height) = _measurer.Measure(text, appearance.Size, wrapWidth, appearance.Style);
        return new TextBlock(text, middle.X - (width / 2), middle.Y - (height / 2), wrapWidth);
    }
}
