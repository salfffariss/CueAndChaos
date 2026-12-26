using Godot;

namespace CueAndChaos.Tests;

internal static class TestInput
{
    public static void Hold(Key key, bool down) =>
        Send(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = down });

    public static void Send(InputEvent input)
    {
        Input.ParseInputEvent(input);
        Input.FlushBufferedEvents();
        input.Dispose();
    }

    public static void Tap(Key key)
    {
        Hold(key, true);
        Hold(key, false);
    }

    public static void Click(bool down, Vector2 point = default, MouseButton button = MouseButton.Left) =>
        Send(new InputEventMouseButton { ButtonIndex = button, Position = point, GlobalPosition = point, Pressed = down });
}
