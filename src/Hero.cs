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

    private const float ShadowOpacity = 0.2f;

    private static readonly Vector3 SunColor = new(0.22f, 0.18f, 0.12f);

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
            _direction = Face(movement);
            targetVelocity = Vector2.Normalize(movement) * (isRunning ? RunSpeed : WalkSpeed);
        }
        else if (_velocity == Vector2.Zero && _animation != _idle)
        {
            Play(_idle);

            // Resting on a whole pixel keeps the picture sharp while the hero stands.
            _position = Vector2.Round(_position);
        }

        _velocity = Approach(_velocity, targetVelocity, Acceleration * elapsed);
        _position += _velocity * elapsed;

        var advance = _animation == _idle ? elapsed : _velocity.Length() * elapsed;
        _progress = (_progress + advance / _animation.Length) % 1f;
    }

    /// <param name="brightness">Strength of the sunlight falling on the hero, from 0 to 1.</param>
    public void Draw(SpriteBatch spriteBatch, float brightness)
    {
        Draw(spriteBatch, Color.White);

        // With zero alpha the sprite is added on top of itself, which lights it up.
        Draw(spriteBatch, new Color(SunColor * brightness) { A = 0 });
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
