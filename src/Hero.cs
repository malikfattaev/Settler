using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Settler;

public class Hero
{
    // Speed in pixels per second.
    private const float WalkSpeed = 45f;
    private const float RunSpeed = 100f;

    // Distance the planted foot travels between two frames. Playback is tied to it so the feet don't slide.
    private const float WalkStep = 3.5f;
    private const float RunStep = 6.5f;

    private const float IdleFrameDuration = 1f / 6f;

    private static readonly Point FrameSize = new(64, 64);
    private static readonly Vector2 FeetOrigin = new(32, 58);
    private static readonly Vector2 FeetToCenter = new(0, -25);

    private readonly Animation _idle;
    private readonly Animation _walk;
    private readonly Animation _run;

    private Animation _animation;
    private float _progress;
    private Direction _direction = Direction.Down;
    private Vector2 _position;

    public Hero(ContentManager content, Vector2 position)
    {
        _idle = new Animation(content.Load<Texture2D>("Hero/Idle"), FrameSize, IdleFrameDuration);
        _walk = new Animation(content.Load<Texture2D>("Hero/Walk"), FrameSize, WalkStep / WalkSpeed);
        _run = new Animation(content.Load<Texture2D>("Hero/Run"), FrameSize, RunStep / RunSpeed);

        _animation = _idle;
        _position = position;
    }

    public Vector2 Center => _position + FeetToCenter;

    public void Update(float elapsed, KeyboardState keyboard)
    {
        var movement = ReadMovement(keyboard);

        if (movement == Vector2.Zero)
        {
            Play(_idle);
        }
        else
        {
            var isRunning = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
            var speed = isRunning ? RunSpeed : WalkSpeed;

            Play(isRunning ? _run : _walk);
            _direction = Face(movement);
            _position += Vector2.Normalize(movement) * speed * elapsed;
        }

        _progress = (_progress + elapsed / _animation.Duration) % 1f;
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        _animation.Draw(spriteBatch, _position, FeetOrigin, _direction, _progress);
    }

    private static Vector2 ReadMovement(KeyboardState keyboard)
    {
        var movement = Vector2.Zero;

        if (keyboard.IsKeyDown(Keys.A) || keyboard.IsKeyDown(Keys.Left))
            movement.X -= 1;
        if (keyboard.IsKeyDown(Keys.D) || keyboard.IsKeyDown(Keys.Right))
            movement.X += 1;
        if (keyboard.IsKeyDown(Keys.W) || keyboard.IsKeyDown(Keys.Up))
            movement.Y -= 1;
        if (keyboard.IsKeyDown(Keys.S) || keyboard.IsKeyDown(Keys.Down))
            movement.Y += 1;

        return movement;
    }

    private void Play(Animation animation)
    {
        if (_animation == animation)
            return;

        // Walk and run share the same leg phases, so switching between them keeps the stride.
        if (_animation == _idle || animation == _idle)
            _progress = 0f;

        _animation = animation;
    }

    /// <summary>On diagonals keeps the current facing while it still matches the movement.</summary>
    private Direction Face(Vector2 movement)
    {
        var horizontal = movement.X < 0 ? Direction.Left : Direction.Right;
        var vertical = movement.Y < 0 ? Direction.Up : Direction.Down;

        if (movement.Y == 0)
            return horizontal;
        if (movement.X == 0)
            return vertical;

        return _direction == vertical ? vertical : horizontal;
    }
}
