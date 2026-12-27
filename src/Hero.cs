using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

public class Hero
{
    // Speed in pixels per second.
    private const float CrouchSpeed = 24f;
    private const float WalkSpeed = 45f;
    private const float RunSpeed = 100f;

    // Below this speed the hero stands, for example when something blocks the way.
    private const float MinStrideSpeed = 5f;

    // Speed change in pixels per second, per second.
    private const float Acceleration = 700f;

    // Distance the planted foot travels between two frames. Playback is tied to it so the feet don't slide.
    private const float CrouchStep = 2.5f;
    private const float WalkStep = 3.5f;
    private const float RunStep = 6.5f;

    private const float IdleFrameDuration = 1f / 6f;

    // In seconds.
    private const float DiagonalHoldTime = 0.08f;
    private const float CrouchDuration = 0.14f;

    private const float ThroughLeavesOpacity = 0.5f;

    private static readonly Point FrameSize = new(64, 64);
    private static readonly Vector2 FeetOrigin = new(32, 58);
    private static readonly Vector2 FeetToCenter = new(0, -25);
    private static readonly Point BodySize = new(20, 48);

    // Half size of the space the feet take on the ground.
    private static readonly Vector2 Footprint = new(7, 4);

    // The boots reach this far towards the viewer from the point between the feet.
    private const float BootReach = 7f;

    private readonly Animation _idle;
    private readonly Animation _walk;
    private readonly Animation _run;
    private readonly Animation _crouchIdle;
    private readonly Animation _crouchWalk;
    private readonly Animation _crouchDown;

    private Animation _animation;
    private float _progress;
    private Direction _direction = Direction.Down;
    private float _turnDelay;
    private Vector2 _position;
    private Vector2 _velocity;

    // From 0 when standing to 1 when fully crouched.
    private float _crouchDepth;

    public Hero(ContentManager content, Vector2 position)
    {
        _idle = new Animation(content.Load<Texture2D>("Hero/Idle"), FrameSize, IdleFrameDuration);
        _walk = new Animation(content.Load<Texture2D>("Hero/Walk"), FrameSize, WalkStep);
        _run = new Animation(content.Load<Texture2D>("Hero/Run"), FrameSize, RunStep);
        _crouchIdle = new Animation(content.Load<Texture2D>("Hero/CrouchIdle"), FrameSize, IdleFrameDuration);
        _crouchWalk = new Animation(content.Load<Texture2D>("Hero/CrouchWalk"), FrameSize, CrouchStep);
        _crouchDown = new Animation(content.Load<Texture2D>("Hero/CrouchDown"), FrameSize, CrouchDuration);

        _animation = _idle;
        _position = position;
    }

    /// <summary>Point where the hero touches the ground.</summary>
    public Vector2 Feet => _position;

    public Vector2 Center => _position + FeetToCenter;

    public Vital Health { get; } = new(100);

    public Vital Food { get; } = new(100);

    /// <summary>Area the hero takes on screen.</summary>
    public Rectangle Body => new(Center.ToPoint() - BodySize / new Point(2), BodySize);

    /// <summary>Objects rooted above this line are behind the hero, the rest are in front.</summary>
    public float Depth => _position.Y + BootReach;

    /// <summary>Current speed in pixels per second.</summary>
    public float Speed => _velocity.Length();

    /// <summary>Whether the hero's feet touch the given area of the ground.</summary>
    public bool StandsOn(Rectangle area)
    {
        return Oval.Overlaps(_position, Footprint, area);
    }

    public void Update(float elapsed, Forest forest)
    {
        var movement = ReadMovement();
        var isMoving = movement != Vector2.Zero;
        var isRunning = isMoving && (PhysicalKeyboard.IsKeyDown(Key.LeftShift) || PhysicalKeyboard.IsKeyDown(Key.RightShift));
        var isCrouching = !isRunning && PhysicalKeyboard.IsKeyDown(Key.C);

        UpdateCrouchDepth(elapsed, isCrouching);

        var speed = isRunning ? RunSpeed : isCrouching ? CrouchSpeed : WalkSpeed;
        var targetVelocity = isMoving ? Vector2.Normalize(movement) * speed : Vector2.Zero;

        _velocity = Approach(_velocity, targetVelocity, Acceleration * elapsed);
        Move(elapsed, forest);

        if (isMoving)
            Turn(GetDirection(movement), elapsed);

        if (Speed < MinStrideSpeed)
            Play(isCrouching ? _crouchIdle : _idle);
        else if (isMoving)
            Play(isRunning ? _run : isCrouching ? _crouchWalk : _walk);

        if (!isMoving && _velocity == Vector2.Zero)
        {
            _turnDelay = 0f;

            // Resting on a whole pixel keeps the picture sharp while the hero stands.
            _position = Vector2.Round(_position);
        }

        var advance = IsResting(_animation) ? elapsed : _velocity.Length() * elapsed;
        _progress = (_progress + advance / _animation.Length) % 1f;
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle visibleArea)
    {
        Draw(spriteBatch, _position, _direction, Color.White, DepthOrder.At(new Vector2(_position.X, Depth), visibleArea));
    }

    /// <summary>Shows the hero through the leaves above.</summary>
    /// <param name="cover">How much the hero is hidden, from 0 to 1.</param>
    public void DrawThroughLeaves(SpriteBatch spriteBatch, float cover)
    {
        Draw(spriteBatch, _position, _direction, Color.White * (cover * ThroughLeavesOpacity), 1f);
    }

    /// <summary>Draws the hero facing the player, in the same pose as in the world.</summary>
    public void DrawPortrait(SpriteBatch spriteBatch, Vector2 feet, Color color)
    {
        Draw(spriteBatch, feet, Direction.Down, color, 0f);
    }

    public void DrawShadow(SpriteBatch spriteBatch)
    {
        Draw(spriteBatch, Shadows.GetSource(_position), _direction, Color.Black, 0f);
    }

    private void Draw(SpriteBatch spriteBatch, Vector2 position, Direction direction, Color color, float layerDepth)
    {
        var isChangingPose = _crouchDepth is > 0f and < 1f;
        var animation = isChangingPose ? _crouchDown : _animation;
        var progress = isChangingPose ? _crouchDepth : _progress;

        animation.Draw(spriteBatch, position, FeetOrigin, direction, progress, color, layerDepth);
    }

    private void Move(float elapsed, Forest forest)
    {
        var start = _position;
        _position += _velocity * elapsed;

        if (forest.TryPushOut(ref _position, ref _velocity, Footprint))
            return;

        _position = start;
        _velocity = Vector2.Zero;
    }

    private void UpdateCrouchDepth(float elapsed, bool isCrouching)
    {
        var change = elapsed / CrouchDuration;
        _crouchDepth = MathHelper.Clamp(_crouchDepth + (isCrouching ? change : -change), 0f, 1f);
    }

    private bool IsResting(Animation animation)
    {
        return animation == _idle || animation == _crouchIdle;
    }

    private static Vector2 ReadMovement()
    {
        var movement = Vector2.Zero;

        if (PhysicalKeyboard.IsKeyDown(Key.A) || PhysicalKeyboard.IsKeyDown(Key.Left))
            movement.X -= 1;
        if (PhysicalKeyboard.IsKeyDown(Key.D) || PhysicalKeyboard.IsKeyDown(Key.Right))
            movement.X += 1;
        if (PhysicalKeyboard.IsKeyDown(Key.W) || PhysicalKeyboard.IsKeyDown(Key.Up))
            movement.Y -= 1;
        if (PhysicalKeyboard.IsKeyDown(Key.S) || PhysicalKeyboard.IsKeyDown(Key.Down))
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

        // All kinds of walking share the same leg phases, so switching between them keeps the stride.
        if (IsResting(_animation) || IsResting(animation))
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
