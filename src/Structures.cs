using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Settler.Items;

namespace Settler;

/// <summary>Everything the hero has placed in the world.</summary>
public class Structures(ContentManager content, Particles particles)
{
    // How high over the bottom of the flames sparks appear, and how far around that point.
    private const float SparkHeight = 12f;

    private const int DustCount = 14;

    // The fire of a placed thing starts a bit later than the thing drops. In seconds.
    private const float IgnitionDelay = 0.3f;

    private const int IgnitionSparkCount = 12;
    private const int SmokeCount = 44;

    private static readonly Vector2 SparkSpread = new(6f, 8f);
    private static readonly Color[] Sparks = [new(255, 240, 180), new(255, 208, 122), new(244, 147, 92)];

    private static readonly Color[] SmokeColors = [new Color(255, 252, 246) * 0.7f, new Color(228, 222, 226) * 0.7f];

    private readonly List<Structure> _structures = [];
    private readonly Random _random = new();

    public IEnumerable<Oval> Solids => _structures.Select(structure => structure.Base);

    public IEnumerable<Light> Lights => _structures.Where(structure => structure.Flames is { Heat: > 0f }).Select(structure => structure.Flames.Light);

    /// <param name="area">Free tiles, as many as the thing takes.</param>
    public void Place(Item item, Rectangle area)
    {
        var kind = item.Places;
        var flames = kind.Fire is { } fire ? new Flames(fire, Load(fire.Sheet), area.Center.ToVector2()) : null;
        var structure = new Structure(item, area, Load(kind.Sheet), flames);

        flames?.Ignite(IgnitionDelay);

        _structures.Add(structure);
        particles.Scatter(ParticleStyle.Chip, Farmland.Clods, DustCount, structure.Front, 1f, new Vector2(kind.Footprint.X, 1f));

        Texture2D Load(string name) => content.Load<Texture2D>($"Nature/{name}");
    }

    public void Remove(Structure structure)
    {
        _structures.Remove(structure);
    }

    public bool Occupies(Rectangle area)
    {
        return _structures.Any(structure => structure.Area.Intersects(area));
    }

    /// <summary>The thing a blow lands on: within reach and in the direction of the aim, or right under it.</summary>
    /// <param name="isExact">Whether only the thing right under the aim counts.</param>
    public Structure Find(Hero hero, Vector2 aim, float reach, bool isExact)
    {
        return _structures
            .Where(structure => Aiming.GetGap(structure.Base, hero.Feet) <= reach)
            .Where(structure => structure.Contains(aim) || !isExact && Aiming.IsAimedAt(structure.Base, hero, aim))
            .MinBy(structure => Vector2.Distance(structure.Middle, aim));
    }

    /// <summary>The fireplace under the given point of the world, if the hero can reach it.</summary>
    public Structure FindFireplace(Hero hero, Vector2 point, float reach)
    {
        return _structures
            .Where(structure => structure.Flames is not null && structure.Contains(point))
            .Where(structure => Aiming.GetGap(structure.Base, hero.Feet) <= reach)
            .MinBy(structure => Vector2.Distance(structure.Middle, point));
    }

    public Structure FindNearestFireplace(Vector2 point)
    {
        return _structures.Where(structure => structure.Flames is not null).MinBy(structure => Vector2.Distance(structure.Middle, point));
    }

    /// <summary>Makes one thing a bit brighter than the rest.</summary>
    /// <param name="target">Nothing to leave them all as they are.</param>
    public void Highlight(Structure target)
    {
        foreach (var structure in _structures)
            structure.IsHighlighted = structure == target;
    }

    /// <summary>Lights the fire, or puts it out if it burns.</summary>
    public void ToggleFire(Structure fireplace)
    {
        if (fireplace.Flames.IsBurning)
        {
            fireplace.Flames.PutOut();
            ScatterOverFire(fireplace, ParticleStyle.Smoke, SmokeColors, SmokeCount);
        }
        else
        {
            fireplace.Flames.Ignite();
            ScatterOverFire(fireplace, ParticleStyle.Spark, Sparks, IgnitionSparkCount);
        }
    }

    public void Update(float elapsed)
    {
        foreach (var structure in _structures)
        {
            structure.Update(elapsed);

            if (structure.Flames is { } flames && _random.NextSingle() < flames.SparksPerSecond * elapsed)
                ScatterOverFire(structure, ParticleStyle.Spark, Sparks, 1);
        }
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle visibleArea)
    {
        foreach (var structure in _structures)
            structure.Draw(spriteBatch, visibleArea);
    }

    public void DrawShadows(SpriteBatch spriteBatch, Shadows shadows)
    {
        foreach (var structure in _structures)
            structure.DrawShadow(spriteBatch, shadows);
    }

    private void ScatterOverFire(Structure fireplace, ParticleStyle style, Color[] colors, int count)
    {
        particles.Scatter(style, colors, count, fireplace.Front, fireplace.Kind.Footprint.Y + SparkHeight, SparkSpread);
    }
}
