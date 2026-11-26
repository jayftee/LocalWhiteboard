using LocalWhiteboard.Domain.Transform;

namespace LocalWhiteboard.Editor.Cursor;

/// <summary>A resize handle, and how far the selection box it is on is rotated: its resize cursor follows both.</summary>
/// <param name="Handle">The handle.</param>
/// <param name="BoxAngle">How far the selection box is rotated, clockwise on screen.</param>
public readonly record struct HandleOnBox(Handle Handle, float BoxAngle = 0f);
