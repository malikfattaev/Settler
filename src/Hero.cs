using System;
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

    // Share of the speed left while the hero swings a weapon on the move.
    private const float SwingSpeedShare = 0.6f;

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

    private const float FallDuration = 0.7f;
    private const float SitDuration = 0.24f;

    // How far from the seat the hero gets up. In pixels.
    private const float GetUpDistance = 8f;

    // After a blow nobody can hurt the hero for a moment, so a crowd is not deadly at once. In seconds.
    private const float ProtectionDuration = 0.6f;

    private const float ThroughLeavesOpacity = 0.5f;

    // How far down the body sinks in every frame of a step, repeated for the other foot.
    private static readonly int[] WalkBob = [0, 1, 0, -1];
    private static readonly int[] RunBob = [0, 1, -1, -2];

    // Parts of the hero drawn separately are that much farther from the viewer than the ones over them.
    private const float LayerStep = 0.00001f;

    private static readonly Point FrameSize = new(64, 64);
    private static readonly Vector2 FeetOrigin = new(32, 58);
    private static readonly Point FallFrameSize = new(96, 96);
    private static readonly Vector2 FallFeetOrigin = new(48, 80);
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
    private readonly Animation _walkLegs;
    private readonly Animation _runLegs;
    private readonly Animation _fall;
    private readonly Animation _sit;
    private readonly Animation _sitDown;
    private readonly Performer _performer;
    private readonly Blush _blush = new();

    private Animation _animation;
    private float _progress;
    private Direction _direction = Direction.Down;
    private float _turnDelay;
    private Vector2 _position;
    private Vector2 _velocity;

    // From 0 when standing to 1 when fully crouched.
    private float _crouchDepth;

    // From 0 when standing to 1 when lying on the ground.
    private float _collapse;

    private float _protectionTime;

    // The last seat, and the place next to it where the hero stands.
    private SittingPlace _seat;
    private Vector2 _standingPlace;

    // From 0 when standing to 1 when sitting.
    private float _sitDepth;

    public Hero(ContentManager content, Vector2 position)
    {
        _idle = new Animation(content.Load<Texture2D>("Hero/Idle"), FrameSize, FeetOrigin, IdleFrameDuration);
        _walk = new Animation(content.Load<Texture2D>("Hero/Walk"), FrameSize, FeetOrigin, WalkStep);
        _run = new Animation(content.Load<Texture2D>("Hero/Run"), FrameSize, FeetOrigin, RunStep);
        _crouchIdle = new Animation(content.Load<Texture2D>("Hero/CrouchIdle"), FrameSize, FeetOrigin, IdleFrameDuration);
        _crouchWalk = new Animation(content.Load<Texture2D>("Hero/CrouchWalk"), FrameSize, FeetOrigin, CrouchStep);
        _crouchDown = new Animation(content.Load<Texture2D>("Hero/CrouchDown"), FrameSize, FeetOrigin, CrouchDuration);

        _walkLegs = new Animation(content.Load<Texture2D>("Hero/WalkLegs"), FrameSize, FeetOrigin, WalkStep);
        _runLegs = new Animation(content.Load<Texture2D>("Hero/RunLegs"), FrameSize, FeetOrigin, RunStep);

        _fall = new Animation(content.Load<Texture2D>("Hero/Fall"), FallFrameSize, FallFeetOrigin, 1f);

        _sit = new Animation(content.Load<Texture2D>("Hero/Sit"), FrameSize, FeetOrigin, IdleFrameDuration);
        _sitDown = new Animation(content.Load<Texture2D>("Hero/SitDown"), FrameSize, FeetOrigin, 1f);

        _performer = new Performer(content, "Hero", Motion.OfHero);

        _animation = _idle;
        _position = position;
    }

    /// <summary>Point where the hero touches the ground.</summary>
    public Vector2 Feet => _position;

    /// <summary>Space the feet take on the ground.</summary>
    public Oval Base => new(_position, Footprint);

    public Vector2 Center => _position + FeetToCenter;

    public Vector2 HeadTop => Center - new Vector2(0f, BodySize.Y / 2f);

    public Direction Direction => _direction;

    public bool IsRunning { get; private set; }

    /// <summary>Whether the player makes the hero go somewhere.</summary>
    public bool IsMoving { get; private set; }

    /// <summary>Whether the hands are free to start something.</summary>
    public bool IsReady => IsUp && _sitDepth == 0f && _performer.IsReady;

    public bool IsSitting { get; private set; }

    public bool IsDead => Health.Value == 0;

    public Vital Health { get; } = new(100);

    public Vital Food { get; } = new(100);

    public Silhouette Silhouette => new(new Rectangle(Center.ToPoint() - BodySize / new Point(2), BodySize), Depth);

    /// <summary>Current speed in pixels per second.</summary>
    public float Speed => _velocity.Length();

    public Walker Walker => new(_position, Speed);

    private float Depth => _collapse > 0f ? _position.Y + Silhouette.LyingReach : _sitDepth > 0f ? _seat.Depth : _position.Y + BootReach;

    /// <summary>Whether the hero is alive and not lying on the ground.</summary>
    private bool IsUp => !IsDead && _collapse == 0f;

    /// <summary>Whether the hero's feet touch the given area of the ground.</summary>
    public bool StandsOn(Rectangle area)
    {
        return Base.Overlaps(area);
    }

    /// <summary>Turns the hero and starts the motion.</summary>
    /// <param name="effect">Called when the motion reaches its effect frame.</param>
    /// <param name="canMove">Whether the hero can walk meanwhile.</param>
    public void Perform(Motion motion, Direction direction, Action effect, bool canMove = false)
    {
        _direction = direction;
        _performer.Start(motion, effect, canMove);
    }

    public void Sit(SittingPlace seat)
    {
        _performer.Stop();
        _seat = seat;
        _standingPlace = _position;
        _direction = seat.Direction;
        _velocity = Vector2.Zero;
        IsSitting = true;
    }

    public void GetUp()
    {
        if (!IsSitting)
            return;

        _standingPlace = _seat.Feet + _seat.Direction.ToVector() * GetUpDistance;
        IsSitting = false;
    }

    /// <param name="damage">Health it takes away.</param>
    /// <returns>False if the hero can't be hurt right now.</returns>
    public bool TryHurt(int damage)
    {
        if (!IsUp || _protectionTime > 0f)
            return false;

        Health.Change(-damage);
        _protectionTime = ProtectionDuration;
        GetUp();
        _blush.Start();

        if (IsDead)
            _performer.Stop();

        return true;
    }

    /// <summary>Brings the dead hero back to life. The hero gets up from the ground in the given place.</summary>
    public void WakeUp(Vector2 position)
    {
        _position = position;
        _velocity = Vector2.Zero;
        _sitDepth = 0f;
        Health.Change(Health.Max);
    }

    public void Update(float elapsed, Obstacles obstacles)
    {
        _performer.Update(elapsed);
        _blush.Update(elapsed);
        _protectionTime -= elapsed;
        _collapse = MathHelper.Clamp(_collapse + (IsDead ? elapsed : -elapsed) / FallDuration, 0f, 1f);

        var movement = IsUp ? ReadMovement() : Vector2.Zero;

        if (movement != Vector2.Zero)
            GetUp();

        if (IsSitting || _sitDepth > 0f)
        {
            UpdateSitting(elapsed);
            return;
        }

        var isSwinging = _performer.CanMove && !_performer.IsReady;
        var isMoving = movement != Vector2.Zero && (isSwinging || _performer.TryLeave());

        IsMoving = movement != Vector2.Zero;

        IsRunning = isMoving && Food.Value > 0 && (PhysicalKeyboard.IsKeyDown(Key.LeftShift) || PhysicalKeyboard.IsKeyDown(Key.RightShift));
        var isCrouching = IsUp && !IsRunning && !_performer.IsActive && PhysicalKeyboard.IsKeyDown(Key.C);

        UpdateCrouchDepth(elapsed, isCrouching);

        var speed = IsRunning ? RunSpeed : isCrouching ? CrouchSpeed : WalkSpeed;

        if (isSwinging)
            speed *= SwingSpeedShare;

        var targetVelocity = isMoving ? Vector2.Normalize(movement) * speed : Vector2.Zero;

        _velocity = _velocity.Approach(targetVelocity, Acceleration * elapsed);
        Move(elapsed, obstacles);

        // The body stays turned to the blow, wherever the legs go.
        if (isMoving && !isSwinging)
            Turn(Directions.Along(movement), elapsed);

        if (Speed < MinStrideSpeed)
            Play(isCrouching ? _crouchIdle : _idle);
        else if (isMoving)
            Play(IsRunning ? _run : isCrouching ? _crouchWalk : _walk);

        if (!isMoving && _velocity == Vector2.Zero)
        {
            _turnDelay = 0f;

            // Resting on a whole pixel keeps the picture sharp while the hero stands.
            _position = Vector2.Round(_position);
        }

        var advance = IsResting(_animation) ? elapsed : _velocity.Length() * elapsed;

        _progress += isSwinging && GetStride().IsBackwards ? -advance / _animation.Length : advance / _animation.Length;
        _progress -= MathF.Floor(_progress);
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle visibleArea)
    {
        Draw(spriteBatch, _position, _direction, _blush.Tint, DepthOrder.At(new Vector2(_position.X, Silhouette.Depth), visibleArea));
    }

    /// <summary>Shows the hero through the leaves above.</summary>
    /// <param name="cover">How much the hero is hidden, from 0 to 1.</param>
    public void DrawThroughLeaves(SpriteBatch spriteBatch, float cover)
    {
        Draw(spriteBatch, _position, _direction, _blush.Tint * (cover * ThroughLeavesOpacity), 1f);
    }

    /// <summary>Draws the hero facing the player, standing or moving as in the world.</summary>
    public void DrawPortrait(SpriteBatch spriteBatch, Vector2 feet, Color color)
    {
        DrawBody(spriteBatch, feet, Direction.Down, color, 0f);
    }

    public void DrawShadow(SpriteBatch spriteBatch, Shadows shadows)
    {
        Draw(spriteBatch, shadows.GetSource(_position), _direction, Color.Black, 0f);
    }

    private void Draw(SpriteBatch spriteBatch, Vector2 position, Direction direction, Color color, float layerDepth)
    {
        if (_collapse > 0f)
            _fall.Draw(spriteBatch, position, direction, _collapse, color, layerDepth);
        else if (_sitDepth > 0f)
            DrawSitting(spriteBatch, position, direction, color, layerDepth);
        else if (_performer.CanMove && Speed >= MinStrideSpeed)
            DrawOnTheMove(spriteBatch, position, direction, color, layerDepth);
        else if (_performer.IsActive)
            _performer.Draw(spriteBatch, position, direction, color, layerDepth);
        else
            DrawBody(spriteBatch, position, direction, color, layerDepth);
    }

    private void DrawSitting(SpriteBatch spriteBatch, Vector2 position, Direction direction, Color color, float layerDepth)
    {
        if (_sitDepth < 1f)
            _sitDown.Draw(spriteBatch, position, direction, _sitDepth, color, layerDepth);
        else
            _sit.Draw(spriteBatch, position, direction, _progress, color, layerDepth);
    }

    private void DrawBody(SpriteBatch spriteBatch, Vector2 position, Direction direction, Color color, float layerDepth)
    {
        var isChangingPose = _crouchDepth is > 0f and < 1f;
        var animation = isChangingPose ? _crouchDown : _animation;
        var progress = isChangingPose ? _crouchDepth : _progress;

        animation.Draw(spriteBatch, position, direction, progress, color, layerDepth);
    }

    /// <summary>The body does its work over the walking legs.</summary>
    private void DrawOnTheMove(SpriteBatch spriteBatch, Vector2 position, Direction direction, Color color, float layerDepth)
    {
        var isRunning = _animation == _run;
        var bob = isRunning ? RunBob : WalkBob;
        var step = (int)(_progress * bob.Length * 2f) % bob.Length;
        var body = position + new Vector2(0f, bob[step]);

        _performer.DrawBehindLegs(spriteBatch, body, direction, color, MathF.Max(0f, layerDepth - LayerStep * 2f));
        (isRunning ? _runLegs : _walkLegs).Draw(spriteBatch, position, GetStride().Legs, _progress, color, MathF.Max(0f, layerDepth - LayerStep));
        _performer.DrawOverLegs(spriteBatch, body, direction, color, layerDepth);
    }

    /// <summary>Where the legs point while the body is turned to the blow. The waist does not turn far, so the hero steps sideways and backwards.</summary>
    private (Direction Legs, bool IsBackwards) GetStride()
    {
        var turn = Directions.GetTurn(_direction, Directions.Along(_velocity));
        var isBackwards = Math.Abs(turn) > 2;

        return (_direction.Turn(isBackwards ? -Math.Sign(turn) * (4 - Math.Abs(turn)) : Math.Sign(turn) * Math.Min(1, Math.Abs(turn))), isBackwards);
    }

    private void Move(float elapsed, Obstacles obstacles)
    {
        var start = _position;
        _position += _velocity * elapsed;

        if (obstacles.TryPushOut(ref _position, ref _velocity, Footprint))
            return;

        _position = start;
        _velocity = Vector2.Zero;
    }

    /// <summary>Moves the hero to the seat and back. Meanwhile the seat does not push the hero away.</summary>
    private void UpdateSitting(float elapsed)
    {
        var change = elapsed / SitDuration;

        _sitDepth = MathHelper.Clamp(_sitDepth + (IsSitting ? change : -change), 0f, 1f);
        _position = Vector2.SmoothStep(_standingPlace, _seat.Feet, _sitDepth);
        _crouchDepth = 0f;
        IsRunning = false;
        IsMoving = false;
        Play(_idle);

        _progress += elapsed / _sit.Length;
        _progress -= MathF.Floor(_progress);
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
}
