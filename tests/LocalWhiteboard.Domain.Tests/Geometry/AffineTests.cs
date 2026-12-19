using LocalWhiteboard.Domain.Geometry;

namespace LocalWhiteboard.Domain.Tests.Geometry;

public sealed class AffineTests
{
    [Fact]
    public void A_move_shifts_both_axes_and_a_resize_leaves_its_opposite_shape_handle_where_it_is()
    {
        var move = Affine.Translate(5, -3);
        Assert.Equal((15f, 17f), (move.MapX(10), move.MapY(20)));

        var resize = Affine.Scale(100, 200, 2, 0.5f);
        Assert.Equal((100f, 200f), (resize.MapX(100), resize.MapY(200)));
        Assert.Equal((120f, 195f), (resize.MapX(110), resize.MapY(190)));
    }

    [Fact]
    public void A_resize_tells_how_much_it_stretches_each_axis_and_a_move_stretches_neither()
    {
        var resize = Affine.Scale(100, 200, 2, 0.5f);
        var move = Affine.Translate(5, -3);

        Assert.Equal((2f, 0.5f), (resize.ScaleX, resize.ScaleY));
        Assert.Equal((1f, 1f), (move.ScaleX, move.ScaleY));
    }
}
