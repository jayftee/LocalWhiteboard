using System.Runtime.InteropServices;
using Microsoft.Graphics.Canvas;

namespace LocalWhiteboard.Rendering.Tests.Support;

/// <summary>Whether this machine can create a Win2D device, which the smoke tests need.</summary>
internal static class GraphicsDevice
{
    public const string SkipReason = "No graphics device on this machine.";

    private static readonly Lazy<bool> _isAvailable = new(Probe);

    public static bool IsAvailable => _isAvailable.Value;

    private static bool Probe()
    {
        try
        {
            using var device = new CanvasDevice();
            return true;
        }
        catch (Exception exception) when (exception is COMException or NotSupportedException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
