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

    private static readonly Vector2 SparkSpread = new(6f, 8f);
    private static readonly Color[] Sparks = [new(255, 240, 180), new(255, 208, 122), new(244, 147, 92)];

    private readonly List<Structure> _structures = [];
    private readonly Random _random = new();

    public IEnumerable<Oval> Solids => _structures.Select(structure => structure.Base);

    public IEnumerable<Light> Lights => _structures.Where(structure => structure.Kind.Fire is not null).Select(structure => structure.Light);

    /// <param name="area">Free tiles, as many as the thing takes.</param>
    public void Place(Item item, Rectangle area)
    {
        var structure = new Structure(item, area, Load(item.Places.Sheet), item.Places.Fire is { } fire ? Load(fire.Sheet) : null);

        _structures.Add(structure);
        particles.Scatter(ParticleStyle.Chip, Farmland.Clods, DustCount, structure.Front, 1f, new Vector2(structure.Kind.Footprint.X, 1f));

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
    public Structure Find(Hero hero, Vector2 aim, float reach)
    {
        return _structures
            .Where(structure => Aiming.GetGap(structure.Base, hero.Feet) <= reach)
            .Where(structure => structure.Contains(aim) || Aiming.IsAimedAt(structure.Base, hero, aim))
            .MinBy(structure => Vector2.Distance(structure.Middle, aim));
    }

    public void Update(float elapsed)
    {
        foreach (var structure in _structures)
        {
            structure.Update(elapsed);

            if (structure.Kind.Fire is { } fire && _random.NextSingle() < fire.SparksPerSecond * structure.Heat * elapsed)
                particles.Scatter(ParticleStyle.Spark, Sparks, 1, structure.Front, structure.Kind.Footprint.Y + SparkHeight, SparkSpread);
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
}
