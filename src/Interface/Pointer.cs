using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Settler.Interface;

/// <summary>
/// The mouse in the coordinates of the interface. The position comes straight from the window:
/// MonoGame counts it from the top of the screen even when the picture starts lower, under the camera notch.
/// </summary>
public class Pointer
{
    private const int WheelNotch = 120;

    private Sdl.MouseButtons _buttons;
    private Sdl.MouseButtons _previousButtons;
    private int _wheel;
    private int _previousWheel;

    public Point Position { get; private set; }

    /// <summary>Position in screen pixels.</summary>
    public Point ScreenPosition { get; private set; }

    /// <summary>The rest of the position, smaller than a pixel of the interface. Lets things follow the pointer smoothly.</summary>
    public Vector2 Remainder { get; private set; }

    public bool IsLeftDown => _buttons.HasFlag(Sdl.MouseButtons.Left);

    public bool IsLeftPressed => IsPressed(Sdl.MouseButtons.Left);

    public bool IsRightPressed => IsPressed(Sdl.MouseButtons.Right);

    /// <summary>Notches the wheel has turned since the last update, positive when scrolling down.</summary>
    public int WheelSteps => (_previousWheel - _wheel) / WheelNotch;

    /// <param name="scale">Screen pixels in a pixel of the interface.</param>
    public void Update(int scale)
    {
        _previousButtons = _buttons;
        _previousWheel = _wheel;

        _buttons = Sdl.GetMouseState(out var x, out var y);
        _wheel = Mouse.GetState().ScrollWheelValue;
        ScreenPosition = new Point(x, y);
        Position = ScreenPosition / new Point(scale);
        Remainder = ScreenPosition.ToVector2() / scale - Position.ToVector2();
    }

    private bool IsPressed(Sdl.MouseButtons button)
    {
        return _buttons.HasFlag(button) && !_previousButtons.HasFlag(button);
    }
}
