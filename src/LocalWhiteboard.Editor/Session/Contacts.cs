using LocalWhiteboard.Editor.Input;

namespace LocalWhiteboard.Editor.Session;

/// <summary>The pointers down on the canvas, in the order they went down, and where each is now.</summary>
internal sealed class Contacts
{
    private readonly List<PointerInput> _pointers = [];

    /// <summary>Gets how many pointers are down.</summary>
    public int Count => _pointers.Count;

    /// <summary>Gets how many fingers are down.</summary>
    public int TouchCount => _pointers.Count(IsTouch);

    /// <summary>Notes a pointer going down.</summary>
    /// <param name="input">The press.</param>
    public void Down(PointerInput input)
    {
        Up(input.Id);
        _pointers.Add(input);
    }

    /// <summary>Notes where a pointer that is down moved to. A pointer that is not down is not noted.</summary>
    /// <param name="input">The move.</param>
    public void Moved(PointerInput input)
    {
        var index = _pointers.FindIndex(pointer => pointer.Id == input.Id);
        if (index >= 0)
        {
            _pointers[index] = input;
        }
    }

    /// <summary>Notes a pointer coming up.</summary>
    /// <param name="id">The pointer's id.</param>
    public void Up(uint id) => _pointers.RemoveAll(pointer => pointer.Id == id);

    /// <summary>Where the first two fingers down are now.</summary>
    /// <returns>The two positions, or null when fewer than two fingers are down.</returns>
    public ((float X, float Y) First, (float X, float Y) Second)? TwoTouches()
    {
        var touches = _pointers.Where(IsTouch).Take(2).ToArray();
        return touches.Length == 2 ? (touches[0].Position, touches[1].Position) : null;
    }

    private static bool IsTouch(PointerInput input) => input.Device == PointerDevice.Touch;
}
