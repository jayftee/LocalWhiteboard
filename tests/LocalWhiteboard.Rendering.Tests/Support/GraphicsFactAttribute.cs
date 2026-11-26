namespace LocalWhiteboard.Rendering.Tests.Support;

/// <summary>A test that needs a graphics device. It is skipped, not failed, on a machine without one.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class GraphicsFactAttribute : FactAttribute
{
    public GraphicsFactAttribute()
    {
        if (GraphicsDevice.IsAvailable == false)
        {
            Skip = GraphicsDevice.SkipReason;
        }
    }
}
