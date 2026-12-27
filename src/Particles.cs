using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>Small bits that fly off things: wood chips, leaves, blades of grass.</summary>
public class Particles
{
    private const int SpriteSize = 4;

    // Every bit has pictures of several turns, changed this many times per second while it flies.
    private const int TurnCount = 3;
    private const float TurnSpeed = 9f;

    private const float FadeDuration = 0.35f;
    private const float FlutterFrequency = 5f;

    // Speed along the ground lost by a bit that has landed, per second.
    private const float Friction = 10f;

    private readonly List<Particle> _particles = [];
    private readonly Random _random = new();
    private readonly Texture2D _sprites;

    public Particles(ContentManager content)
    {
        _sprites = content.Load<Texture2D>("Nature/Bits");
    }

    /// <param name="ground">Point of the ground under the bits.</param>
    /// <param name="height">How high over the ground they appear.</param>
    /// <param name="spread">How far from that point they can appear, along the ground and upwards.</param>
    /// <param name="drift">Speed all the bits have in common.</param>
    public void Scatter(ParticleStyle style, Color[] colors, int count, Vector2 ground, float height, Vector2 spread, Vector2 drift = default)
    {
        if (colors.Length == 0)
            return;

        for (var i = 0; i < count; i++)
        {
            var angle = _random.NextSingle() * MathHelper.TwoPi;
            var speed = _random.NextSingle() * style.Speed;

            _particles.Add(new Particle
            {
                Style = style,
                Color = colors[_random.Next(colors.Length)],
                Ground = ground + new Vector2(GetOffset(spread.X), 0f),
                Height = MathF.Max(0f, height + GetOffset(spread.Y)),
                Velocity = drift + new Vector2(MathF.Cos(angle), MathF.Sin(angle) * 0.5f) * speed,
                Rise = (_random.NextSingle() * 0.7f + 0.3f) * style.Lift,
                Phase = angle,
                Turn = _random.NextSingle() * TurnCount,
                TimeLeft = (_random.NextSingle() * 0.5f + 0.5f) * style.Lifetime
            });
        }
    }

    public void Update(float elapsed)
    {
        foreach (var particle in _particles)
            particle.Update(elapsed);

        _particles.RemoveAll(particle => particle.TimeLeft <= 0f);
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle visibleArea)
    {
        foreach (var particle in _particles)
        {
            var position = particle.Ground - new Vector2(0f, particle.Height);
            var color = particle.Color * MathF.Min(1f, particle.TimeLeft / FadeDuration);

            var source = new Rectangle((particle.Style.Shape + (int)particle.Turn % TurnCount) * SpriteSize, 0, SpriteSize, SpriteSize);

            spriteBatch.Draw(_sprites, position, source, color, 0f, new Vector2(SpriteSize / 2), 1f, SpriteEffects.None, DepthOrder.At(particle.Ground, visibleArea));
        }
    }

    private float GetOffset(float range)
    {
        return (_random.NextSingle() * 2f - 1f) * range;
    }

    private class Particle
    {
        public ParticleStyle Style { get; init; }
        public Color Color { get; init; }
        public Vector2 Ground { get; set; }
        public float Height { get; set; }
        public Vector2 Velocity { get; set; }
        public float Rise { get; set; }
        public float Phase { get; init; }
        public float Turn { get; set; }
        public float TimeLeft { get; set; }

        public void Update(float elapsed)
        {
            TimeLeft -= elapsed;

            if (Height > 0f)
            {
                Turn += TurnSpeed * elapsed;
                Rise = MathF.Max(Rise - Style.Gravity * elapsed, -Style.FallSpeed);
                Height = MathF.Max(0f, Height + Rise * elapsed);
                Ground += new Vector2(MathF.Sin(TimeLeft * FlutterFrequency + Phase) * Style.Flutter * elapsed, 0f);
            }
            else
            {
                Velocity *= MathF.Exp(-Friction * elapsed);
            }

            Ground += Velocity * elapsed;
        }
    }
}
