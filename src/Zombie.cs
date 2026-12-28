using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>Shuffles around until it sees the hero, then follows and bites. Keeps away from fires.</summary>
public class Zombie : IEnemy
{
    private const int MaxHealth = 100;

    // One bite.
    private const int Damage = 18;

    // How fast blood flies away from the teeth.
    private const float BloodDrift = 40f;

    // Gap to the hero at which it starts to bite, and the longest one at which the teeth reach. A quick step back saves the hero.
    private const float BiteReach = 17f;
    private const float HitReach = 24f;
    private const float HitArc = 150f;

    // How far it notices the hero, and how far the hero has to get to be forgotten.
    private const float SightDistance = 210f;
    private const float ForgetDistance = 330f;

    // Share of the speed when it follows nobody.
    private const float WanderSpeedShare = 0.55f;

    // Below this speed it stands.
    private const float MinStrideSpeed = 4f;

    // Speed change in pixels per second, per second, and speed lost by a thrown body, per second.
    private const float Acceleration = 220f;
    private const float Friction = 6f;

    // Part of the light of a fire it does not dare to enter, and the width of the edge where it stops.
    private const float FearedLightShare = 0.55f;
    private const float FearEdge = 14f;

    // At the edge of the light it stops instead of creeping along it when this little of its way is left.
    private const float MinWayAlongFire = 0.3f;

    // It strolls to places around the hero, so sooner or later they meet. In pixels and seconds.
    private const float StrollDistance = 200f;
    private const float ArrivalDistance = 12f;
    private const float MaxStrollDuration = 14f;
    private const float MaxRestDuration = 2.5f;

    // When something blocks the way, it goes sideways for a while. In seconds.
    private const float Patience = 0.4f;
    private const float DetourDuration = 0.8f;
    private const float BlockedSpeedShare = 0.3f;

    // It turns only when the way leaves this arc, in degrees. A bit wider than an eighth of a circle, so it does not twitch between two sides.
    private const float TurnArc = 62f;

    // In seconds.
    private const float StaggerDuration = 0.25f;
    private const float FallDuration = 0.7f;
    private const float LyingDuration = 6f;
    private const float FadeDuration = 1.2f;

    private const float IdleFrameDuration = 1f / 7f;

    // Distance the planted foot travels between two frames.
    private const float Step = 2.4f;

    private const float ThroughLeavesOpacity = 0.5f;

    private const int BloodCount = 14;
    private const float BloodHeight = 26f;

    private static readonly Point FrameSize = new(96, 96);
    private static readonly Vector2 FeetOrigin = new(48, 80);
    private static readonly Point BodySize = new(20, 48);

    // The boots reach this far towards the viewer from the point between the feet.
    private const float BootReach = 7f;

    private static readonly Vector2 BloodSpread = new(4f, 7f);
    private static readonly Color[] Blood = [new(178, 92, 112), new(150, 78, 104), new(147, 184, 148)];
    private static readonly Color[] HeroBlood = [new(232, 108, 104), new(204, 82, 88)];

    private readonly Random _random = new();
    private readonly Particles _particles;
    private readonly Performer _performer;
    private readonly Animation _idle;
    private readonly Animation _walk;
    private readonly Animation _chase;
    private readonly Animation _fall;
    private readonly Vital _health = new(MaxHealth);
    private readonly Blush _blush = new();
    private readonly float _speed;

    private Vector2 _position;
    private Vector2 _velocity;
    private Direction _direction = Direction.Down;
    private Animation _animation;
    private float _progress;

    private float _staggerTime;
    private float _deadTime;

    private Vector2 _destination;
    private float _strollTime;
    private float _restTime;

    private float _blockedTime;
    private float _detourTime;
    private int _detourSide = 1;

    /// <param name="speed">When it follows the hero, in pixels per second.</param>
    public Zombie(ContentManager content, Particles particles, Vector2 position, float speed)
    {
        _particles = particles;
        _position = position;
        _destination = position;
        _speed = speed;

        _performer = new Performer(content, "Zombie", Motion.OfZombie);
        _idle = Load("Idle", IdleFrameDuration);
        _walk = Load("Walk", Step);
        _chase = Load("Chase", Step);
        _fall = Load("Fall", 1f);
        _animation = _idle;

        Animation Load(string sheet, float frameLength) => new(content.Load<Texture2D>($"Zombie/{sheet}"), FrameSize, FeetOrigin, frameLength);
    }

    /// <summary>Half size of the space its feet take on the ground.</summary>
    public static Vector2 Footprint { get; } = new(7, 4);

    public Oval Base => new(_position, Footprint);

    public Walker Walker => new(_position, _velocity.Length());

    public Silhouette Silhouette => new(new Rectangle(_position.ToPoint() - new Point(BodySize.X / 2, BodySize.Y), BodySize), _position.Y + (IsDead ? Silhouette.LyingReach : BootReach));

    public bool IsDead => _health.Value == 0;

    /// <summary>Whether it has seen the hero and follows.</summary>
    public bool IsChasing { get; private set; }

    /// <summary>Whether nothing is left of the dead body.</summary>
    public bool IsGone => _deadTime >= LyingDuration + FadeDuration;

    private float Opacity => MathHelper.Clamp((LyingDuration + FadeDuration - _deadTime) / FadeDuration, 0f, 1f);

    /// <summary>Whether it is too close to the fire to stay there.</summary>
    public static bool Fears(Light fire, Vector2 position)
    {
        return Vector2.Distance(fire.Position, position) < fire.Reach * FearedLightShare;
    }

    public void TakeBlow(int damage, Vector2 push)
    {
        _health.Change(-damage);
        _velocity = push;
        _staggerTime = StaggerDuration;
        _direction = Directions.Along(-push);
        _performer.Stop();
        _blush.Start();
        _particles.Scatter(ParticleStyle.Chip, Blood, BloodCount, _position, BloodHeight, BloodSpread, push * 0.3f);
        IsChasing = !IsDead;
    }

    /// <param name="fires">Lights it is afraid of.</param>
    /// <param name="crowd">Everybody who takes a place on the ground around.</param>
    public void Update(float elapsed, Hero hero, IReadOnlyCollection<Light> fires, IEnumerable<Oval> crowd, Obstacles obstacles)
    {
        _performer.Update(elapsed);
        _blush.Update(elapsed);

        if (IsDead)
            _deadTime += elapsed;

        if (IsDead || _staggerTime > 0f)
        {
            _staggerTime -= elapsed;
            _velocity *= MathF.Exp(-Friction * elapsed);
            Move(elapsed, crowd, obstacles);
            Play(_idle, elapsed);
            return;
        }

        LookFor(hero);

        var isAfraid = fires.Any(fire => Fears(fire, _position));

        if (IsChasing && !isAfraid && _performer.IsReady && CanReach(hero, BiteReach, obstacles))
            Bite(hero, obstacles);

        var way = KeepFromFires(ChooseWay(elapsed, hero), fires);

        if (way != Vector2.Zero && !_performer.TryLeave())
            way = Vector2.Zero;

        TurnTo(way == Vector2.Zero && IsChasing ? hero.Feet - _position : way);

        way = GoAround(way, elapsed);

        var speed = IsChasing || isAfraid ? _speed : _speed * WanderSpeedShare;
        var start = _position;

        _velocity = _velocity.Approach(way * speed, Acceleration * elapsed);
        Move(elapsed, crowd, obstacles);
        NoticeObstacle(Vector2.Distance(start, _position) < way.Length() * speed * BlockedSpeedShare * elapsed, elapsed);

        if (_velocity.Length() < MinStrideSpeed)
            Play(_idle, elapsed);
        else
            Play(IsChasing ? _chase : _walk, _velocity.Length() * elapsed);
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle visibleArea)
    {
        Draw(spriteBatch, _position, _blush.Tint * Opacity, DepthOrder.At(new Vector2(_position.X, Silhouette.Depth), visibleArea));
    }

    /// <summary>Shows the zombie through the leaves above.</summary>
    /// <param name="cover">How much it is hidden, from 0 to 1.</param>
    public void DrawThroughLeaves(SpriteBatch spriteBatch, float cover)
    {
        Draw(spriteBatch, _position, _blush.Tint * (cover * ThroughLeavesOpacity), 1f);
    }

    public void DrawShadow(SpriteBatch spriteBatch, Shadows shadows)
    {
        Draw(spriteBatch, shadows.GetSource(_position), Color.Black * Opacity, 0f);
    }

    private void Draw(SpriteBatch spriteBatch, Vector2 position, Color color, float layerDepth)
    {
        if (IsDead)
            _fall.Draw(spriteBatch, position, _direction, MathF.Min(1f, _deadTime / FallDuration), color, layerDepth);
        else if (_performer.IsActive)
            _performer.Draw(spriteBatch, position, _direction, color, layerDepth);
        else
            _animation.Draw(spriteBatch, position, _direction, _progress, color, layerDepth);
    }

    private bool CanReach(Hero hero, float reach, Obstacles obstacles)
    {
        return Aiming.GetGap(hero.Base, _position) <= reach && !obstacles.Separate(_position, hero.Feet);
    }

    private void LookFor(Hero hero)
    {
        IsChasing = !hero.IsDead && Vector2.Distance(hero.Feet, _position) < (IsChasing ? ForgetDistance : SightDistance);
    }

    private void Bite(Hero hero, Obstacles obstacles)
    {
        var way = hero.Feet - _position;

        _direction = Directions.Along(way);
        _performer.Start(Motion.Bite, () =>
        {
            var isInReach = CanReach(hero, HitReach, obstacles) && Aiming.IsWithin(hero.Feet - _position, way, HitArc);

            if (isInReach && hero.TryHurt(Damage))
                _particles.Scatter(ParticleStyle.Chip, HeroBlood, BloodCount, hero.Feet, BloodHeight, BloodSpread, way.ToUnit() * BloodDrift);
        });
    }

    /// <summary>The way to the hero, or to some place around if the hero is not seen.</summary>
    /// <returns>Zero to stay in place.</returns>
    private Vector2 ChooseWay(float elapsed, Hero hero)
    {
        if (IsChasing)
            return Aiming.GetGap(hero.Base, _position) > BiteReach ? (hero.Feet - _position).ToUnit() : Vector2.Zero;

        if (_restTime > 0f)
        {
            _restTime -= elapsed;
            return Vector2.Zero;
        }

        _strollTime -= elapsed;

        if (_strollTime > 0f && Vector2.Distance(_destination, _position) > ArrivalDistance)
            return (_destination - _position).ToUnit();

        var angle = _random.NextSingle() * MathHelper.TwoPi;

        _destination = hero.Feet + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * (_random.NextSingle() * StrollDistance);
        _strollTime = MaxStrollDuration;
        _restTime = _random.NextSingle() * MaxRestDuration;

        return Vector2.Zero;
    }

    /// <summary>Changes the way so it does not lead into the light of a fire, and leads out of it.</summary>
    private Vector2 KeepFromFires(Vector2 way, IEnumerable<Light> fires)
    {
        foreach (var fire in fires)
        {
            var fromFire = _position - fire.Position;
            var distance = fromFire.Length() - fire.Reach * FearedLightShare;
            var outside = fromFire.ToUnit();

            if (distance < 0f)
                return outside;

            var approach = -Vector2.Dot(way, outside);

            if (distance > FearEdge || approach <= 0f)
                continue;

            way += outside * approach;

            if (way.Length() < MinWayAlongFire)
                return Vector2.Zero;
        }

        return way.ToUnit();
    }

    private void TurnTo(Vector2 way)
    {
        // The bite goes where it was aimed.
        if (way != Vector2.Zero && !_performer.IsActive && !Aiming.IsWithin(way, _direction.ToVector(), TurnArc))
            _direction = Directions.Along(way);
    }

    private Vector2 GoAround(Vector2 way, float elapsed)
    {
        _detourTime -= elapsed;

        return _detourTime > 0f ? new Vector2(-way.Y, way.X) * _detourSide : way;
    }

    private void NoticeObstacle(bool isBlocked, float elapsed)
    {
        _blockedTime = isBlocked ? _blockedTime + elapsed : 0f;

        if (_blockedTime < Patience)
            return;

        // The other side next time, in case this one is closed as well.
        _detourSide = -_detourSide;
        _detourTime = DetourDuration;
        _blockedTime = 0f;
    }

    private void Move(float elapsed, IEnumerable<Oval> crowd, Obstacles obstacles)
    {
        var start = _position;

        _position += _velocity * elapsed;

        foreach (var neighbour in crowd)
            neighbour.PushOut(ref _position, ref _velocity, Footprint);

        if (obstacles.TryPushOut(ref _position, ref _velocity, Footprint))
            return;

        _position = start;
        _velocity = Vector2.Zero;
    }

    private void Play(Animation animation, float advance)
    {
        if (_animation != animation)
        {
            // Both kinds of walking share the same leg phases.
            if (_animation == _idle || animation == _idle)
                _progress = 0f;

            _animation = animation;
        }

        _progress += advance / _animation.Length;
        _progress -= MathF.Floor(_progress);
    }
}
