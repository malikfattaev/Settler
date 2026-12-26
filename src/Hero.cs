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

    // Speed change in pixels per second, per second.
    private const float Acceleration = 700f;

    // Distance the planted foot travels between two frames. Playback is tied to it so the feet don't slide.
    private const float WalkStep = 3.5f;
    private const float RunStep = 6.5f;

    private const float IdleFrameDuration = 1f / 6f;

    // In seconds.
    private const float DiagonalHoldTime = 0.08f;

    private const float ShadowOpacity = 0.2f;

    private static readonly Point FrameSize = new(64, 64);
    private static readonly Vector2 FeetOrigin = new(32, 58);
    private static readonly Vector2 FeetToCenter = new(0, -25);

    private readonly Animation _idle;
    private readonly Animation _walk;
    private readonly Animation _run;

    private Animation _animation;
    private float _progress;
    private Direction _direction = Direction.Down;
    private float _turnDelay;
    private Vector2 _position;
    private Vector2 _velocity;

    public Hero(ContentManager content, Vector2 position)
    {
        _idle = new Animation(content.Load<Texture2D>("Hero/Idle"), FrameSize, IdleFrameDuration);
        _walk = new Animation(content.Load<Texture2D>("Hero/Walk"), FrameSize, WalkStep);
        _run = new Animation(content.Load<Texture2D>("Hero/Run"), FrameSize, RunStep);

        _animation = _idle;
        _position = position;
    }

    /// <summary>Point where the hero touches the ground.</summary>
    public Vector2 Feet => _position;

    public Vector2 Center => _position + FeetToCenter;

    public void Update(float elapsed, KeyboardState keyboard)
    {
        var movement = ReadMovement(keyboard);
        var targetVelocity = Vector2.Zero;

        if (movement != Vector2.Zero)
        {
            var isRunning = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);

            Play(isRunning ? _run : _walk);
            Turn(GetDirection(movement), elapsed);
            targetVelocity = Vector2.Normalize(movement) * (isRunning ? RunSpeed : WalkSpeed);
        }
        else if (_velocity == Vector2.Zero && _animation != _idle)
        {
            Play(_idle);
            _turnDelay = 0f;

            // Resting on a whole pixel keeps the picture sharp while the hero stands.
            _position = Vector2.Round(_position);
        }

        _velocity = Approach(_velocity, targetVelocity, Acceleration * elapsed);
        _position += _velocity * elapsed;

        var advance = _animation == _idle ? elapsed : _velocity.Length() * elapsed;
        _progress = (_progress + advance / _animation.Length) % 1f;
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        Draw(spriteBatch, Color.White);
    }

    public void DrawShadow(SpriteBatch spriteBatch)
    {
        Draw(spriteBatch, Color.Black * ShadowOpacity);
    }

    private void Draw(SpriteBatch spriteBatch, Color color)
    {
        _animation.Draw(spriteBatch, _position, FeetOrigin, _direction, _progress, color);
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

    private static Vector2 Approach(Vector2 current, Vector2 target, float maxChange)
    {
        var change = target - current;

        return change.Length() <= maxChange ? target : current + Vector2.Normalize(change) * maxChange;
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

    private void Turn(Direction direction, float elapsed)
    {
        if (direction == _direction)
        {
            _turnDelay = 0f;
            return;
        }

        _turnDelay += elapsed;

        // Two keys are never released at once. The pause keeps the hero from twitching sideways when a diagonal move ends.
        if (IsDiagonal(_direction) && !IsDiagonal(direction) && _turnDelay < DiagonalHoldTime)
            return;

        _direction = direction;
        _turnDelay = 0f;
    }

    private static bool IsDiagonal(Direction direction)
    {
        return direction is Direction.DownLeft or Direction.DownRight or Direction.UpLeft or Direction.UpRight;
    }

    private static Direction GetDirection(Vector2 movement)
    {
        return (movement.X, movement.Y) switch
        {
            (< 0f, < 0f) => Direction.UpLeft,
            (> 0f, < 0f) => Direction.UpRight,
            (< 0f, > 0f) => Direction.DownLeft,
            (> 0f, > 0f) => Direction.DownRight,
            (< 0f, _) => Direction.Left,
            (> 0f, _) => Direction.Right,
            (_, < 0f) => Direction.Up,
            _ => Direction.Down
        };
    }
}
