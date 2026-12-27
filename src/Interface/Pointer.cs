using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Settler.Interface;

/// <summary>The mouse in the coordinates of the interface.</summary>
public class Pointer
{
    private const int WheelNotch = 120;

    private MouseState _current;
    private MouseState _previous;

    public Point Position { get; private set; }

    public bool IsLeftDown => _current.LeftButton == ButtonState.Pressed;

    public bool IsLeftPressed => IsLeftDown && _previous.LeftButton == ButtonState.Released;

    public bool IsRightPressed => _current.RightButton == ButtonState.Pressed && _previous.RightButton == ButtonState.Released;

    /// <summary>Notches the wheel has turned since the last update, positive when scrolling down.</summary>
    public int WheelSteps => (_previous.ScrollWheelValue - _current.ScrollWheelValue) / WheelNotch;

    /// <param name="scale">Screen pixels in a pixel of the interface.</param>
    public void Update(MouseState state, int scale)
    {
        _previous = _current;
        _current = state;
        Position = new Point(state.X / scale, state.Y / scale);
    }
}
