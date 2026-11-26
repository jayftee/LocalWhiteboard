namespace LocalWhiteboard.Rendering.Tests.Support;

/// <summary>A theory that needs a graphics device. It is skipped, not failed, on a machine without one.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class GraphicsTheoryAttribute : TheoryAttribute
{
    public GraphicsTheoryAttribute()
    {
        if (GraphicsDevice.IsAvailable == false)
        {
            Skip = GraphicsDevice.SkipReason;
        }
    }
}
