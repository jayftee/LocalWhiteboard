using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;

namespace LocalWhiteboard.Domain.Tests.Document;

/// <summary>The workspace: 100,000 x 100,000 units, from -50,000 to +50,000.</summary>
public sealed class WorkspaceTests
{
    private const float Edge = BoardLimits.WorkspaceExtent;

    public static TheoryData<Bounds> Crossing =>
    [
        new Bounds(Edge - 5, 0, 10, 10),
        new Bounds(-Edge - 1, 0, 10, 10),
        new Bounds(0, Edge - 5, 10, 10),
        new Bounds(0, -Edge - 1, 10, 10),
        new Bounds(0, Edge, 1, 1),
    ];

    [Fact]
    public void The_whole_workspace_and_anything_inside_it_fits()
    {
        Assert.True(Workspace.Contains(new Bounds(-Edge, -Edge, 2 * Edge, 2 * Edge)));
        Assert.True(Workspace.Contains(new Bounds(0, 0, 10, 10)));
    }

    [Theory]
    [MemberData(nameof(Crossing))]
    public void Anything_crossing_any_edge_does_not_fit(Bounds box) => Assert.False(Workspace.Contains(box));

    [Fact]
    public void At_the_very_edge_one_step_of_a_coordinate_is_well_under_a_pixel_at_the_highest_zoom()
    {
        const float HighestZoom = 20f;

        var step = MathF.BitIncrement(Edge) - Edge;

        Assert.True(step * HighestZoom < 0.25f, $"one step is {step} units = {step * HighestZoom} px at 20x");
    }
}
