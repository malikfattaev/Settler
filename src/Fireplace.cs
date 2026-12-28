using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Settler.Items;

namespace Settler;

/// <summary>A place for a fire. The hero lights it and puts it out.</summary>
public class Fireplace : Structure
{
    // How high over the bottom of the flames sparks appear, and how far around that point.
    private const float SparkHeight = 12f;

    // The fire of a new fireplace starts a bit later than the thing drops. In seconds.
    private const float IgnitionDelay = 0.3f;

    private const int IgnitionSparkCount = 12;
    private const int SmokeCount = 44;

    private static readonly Vector2 SparkSpread = new(6f, 8f);
    private static readonly Color[] Sparks = [new(255, 240, 180), new(255, 208, 122), new(244, 147, 92)];
    private static readonly Color[] SmokeColors = [new Color(255, 252, 246) * 0.7f, new Color(228, 222, 226) * 0.7f];

    private readonly Particles _particles;
    private readonly Texture2D _sheet;
    private readonly Flames _flames;
    private readonly Random _random = new();

    public Fireplace(Item item, Rectangle area, ContentManager content, Particles particles) : base(item, area, isTurned: false)
    {
        _particles = particles;
        _sheet = content.Load<Texture2D>(Kind.Sheet);
        _flames = new Flames(Kind.Fire, content.Load<Texture2D>(Kind.Fire.Sheet), Middle);
        _flames.Ignite(IgnitionDelay);
    }

    public override float TouchReach => 44f;

    public bool IsWarm => _flames.Heat > 0f;

    public Light Light => _flames.Light;

    /// <summary>Lights the fire, or puts it out if it burns.</summary>
    public override void Touch(Hero hero, Structures structures)
    {
        if (_flames.IsBurning)
        {
            _flames.PutOut();
            Scatter(ParticleStyle.Smoke, SmokeColors, SmokeCount);
        }
        else
        {
            _flames.Ignite();
            Scatter(ParticleStyle.Spark, Sparks, IgnitionSparkCount);
        }
    }

    public override bool Contains(Vector2 point)
    {
        return base.Contains(point) || _flames.Contains(point);
    }

    public override void Update(float elapsed)
    {
        base.Update(elapsed);
        _flames.Update(elapsed);

        if (_random.NextSingle() < _flames.SparksPerSecond * elapsed)
            Scatter(ParticleStyle.Spark, Sparks, 1);
    }

    public override void Draw(SpriteBatch spriteBatch, Rectangle visibleArea)
    {
        base.Draw(spriteBatch, visibleArea);

        // On the next line of the ground, to stay in front of the fireplace itself.
        _flames.Draw(spriteBatch, new Vector2(Offset.X, 0f), DepthOrder.At(Front + Vector2.UnitY * 2f, visibleArea));
    }

    /// <summary>The cold fireplace, and the glowing embers over it while it burns.</summary>
    protected override IEnumerable<StructurePart> GetParts()
    {
        var size = new Point(_sheet.Width / 2, _sheet.Height);
        var origin = new Vector2(size.X / 2, size.X / 2);

        yield return new StructurePart(_sheet, new Rectangle(Point.Zero, size), Middle, origin, Front.Y);

        if (IsWarm)
            yield return new StructurePart(_sheet, new Rectangle(new Point(size.X, 0), size), Middle, origin, Front.Y + 1f, MathF.Min(1f, _flames.Heat));
    }

    private void Scatter(ParticleStyle style, Color[] colors, int count)
    {
        _particles.Scatter(style, colors, count, Front, Footprint.Y + SparkHeight, SparkSpread);
    }
}
