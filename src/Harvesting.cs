using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Settler.Items;

namespace Settler;

/// <summary>Breaks trees, rocks, stumps and bushes with tools and gives what they are made of.</summary>
public class Harvesting(Forest forest, Structures structures, Particles particles, Drops drops)
{
    // How high tools hit.
    private const float BlowHeight = 18f;

    private const int ChipCount = 14;
    private const int LeafCount = 8;

    // Bits of an object that falls to pieces.
    private const int PieceCount = 36;

    // Speed the chips get towards the one who hits.
    private const float ChipDrift = 35f;

    // Leaves torn off when the tree hits the ground, and how far from the stump its middle and its logs are.
    private const int FallLeafCount = 60;
    private const float FallenMiddle = 105f;
    private const float FallenHalfLength = 70f;
    private const float FallenHalfWidth = 40f;
    private const float LogDistance = 36f;
    private const float LogSpread = 28f;

    // Soil around the roots of a torn plant and leaves it loses when it drops.
    private const int RootClodCount = 18;
    private const int TornLeafCount = 34;

    // Blows taken by objects that still stand.
    private readonly Dictionary<Point, int> _damage = [];

    private readonly List<FallingTree> _fallingTrees = [];
    private readonly List<TornPlant> _tornPlants = [];

    /// <param name="tool">What the object is hit with. Only the right tool damages it.</param>
    /// <param name="from">Where the one who hits stands.</param>
    public void Hit(Prop prop, Item tool, Vector2 from)
    {
        var kind = prop.Kind;
        var side = prop.Root.X < from.X ? -1 : 1;

        forest.Shake(prop, side);
        ScatterBits(prop, from);

        if (kind.Toughness == 0 || tool.Breaks != kind.Material)
            return;

        var damage = _damage.GetValueOrDefault(prop.Cell) + 1;

        if (damage < kind.Toughness)
        {
            _damage[prop.Cell] = damage;
            return;
        }

        _damage.Remove(prop.Cell);
        forest.Replace(prop, kind.Remains);

        if (kind.HasCrown)
            _fallingTrees.Add(new FallingTree(prop, side));
        else if (kind.Material == Material.Plant)
            TearOut(prop, from, side);
        else
            Crumble(prop);
    }

    /// <summary>Hits a thing placed by the hero. The right tool turns it back into an item.</summary>
    public void Hit(Structure structure, Item tool, Vector2 from)
    {
        var kind = structure.Kind;

        structure.Shake(structure.Middle.X < from.X ? -1 : 1);
        particles.Scatter(ParticleStyle.Chip, PropCatalog.BarkChips, ChipCount, structure.Front, structure.Footprint.Y, structure.Footprint * 0.5f);

        if (tool.Breaks != kind.Material || ++structure.Damage < kind.Toughness)
            return;

        structures.Remove(structure);
        particles.Scatter(ParticleStyle.Chip, PropCatalog.BarkChips, PieceCount, structure.Front, structure.Footprint.Y, structure.Footprint);
        drops.Scatter(new ItemStack(structure.Item, 1), structure.Middle);
    }

    public void Update(float elapsed)
    {
        foreach (var fallingTree in _fallingTrees)
        {
            if (fallingTree.Update(elapsed))
                Land(fallingTree);
        }

        foreach (var tornPlant in _tornPlants)
        {
            if (tornPlant.Update(elapsed))
                Land(tornPlant);
        }

        _fallingTrees.RemoveAll(fallingTree => fallingTree.IsGone);
        _tornPlants.RemoveAll(tornPlant => tornPlant.IsGone);
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle visibleArea)
    {
        foreach (var fallingTree in _fallingTrees)
            fallingTree.Draw(spriteBatch, visibleArea);

        foreach (var tornPlant in _tornPlants)
            tornPlant.Draw(spriteBatch, visibleArea);
    }

    public void DrawShadows(SpriteBatch spriteBatch, Shadows shadows)
    {
        foreach (var fallingTree in _fallingTrees)
            fallingTree.DrawShadow(spriteBatch, shadows);

        foreach (var tornPlant in _tornPlants)
            tornPlant.DrawShadow(spriteBatch, shadows);
    }

    private void ScatterBits(Prop prop, Vector2 from)
    {
        var way = from - prop.Root;
        var drift = way == Vector2.Zero ? Vector2.Zero : Vector2.Normalize(way) * ChipDrift;
        var surface = prop.Front + new Vector2(Math.Sign(way.X) * prop.Kind.Footprint.X * 0.6f, 1f);
        var height = MathF.Min(BlowHeight, prop.Kind.Height * 0.5f);

        particles.Scatter(ParticleStyle.Chip, prop.Kind.Chips, ChipCount, surface, height, new Vector2(2f, 3f), drift);

        // Leaves come from the crown, all over its width.
        particles.Scatter(ParticleStyle.Leaf, prop.Kind.Leaves, LeafCount, prop.Front, prop.Kind.Height * 0.55f, new Vector2(28f, 20f));
    }

    /// <summary>Turns the object into a cloud of bits and what it gives.</summary>
    private void Crumble(Prop prop)
    {
        var radius = prop.Kind.Footprint.X;

        particles.Scatter(ParticleStyle.Chip, prop.Kind.Chips, PieceCount, prop.Front, prop.Kind.Height * 0.3f, new Vector2(radius, prop.Kind.Height * 0.2f));

        foreach (var stack in prop.Kind.Yield)
            drops.Scatter(stack, prop.Root, radius * 0.5f);
    }

    /// <summary>Sends the plant flying away from the one who hits.</summary>
    private void TearOut(Prop plant, Vector2 from, int side)
    {
        var way = plant.Root - from;

        _tornPlants.Add(new TornPlant(plant, way == Vector2.Zero ? Vector2.Zero : Vector2.Normalize(way), side));
        particles.Scatter(ParticleStyle.Chip, plant.Kind.Chips, RootClodCount, plant.Root, 1f, new Vector2(plant.Kind.Footprint.X * 0.6f, 1f));
    }

    private void Land(TornPlant tornPlant)
    {
        var kind = tornPlant.Plant.Kind;
        var radius = kind.Footprint.X;

        particles.Scatter(ParticleStyle.Leaf, kind.Leaves, TornLeafCount, tornPlant.Ground, kind.Height * 0.4f, new Vector2(radius, kind.Height * 0.4f));

        foreach (var stack in kind.Yield)
            drops.Scatter(stack, tornPlant.Ground, radius * 0.5f);
    }

    private void Land(FallingTree fallingTree)
    {
        var tree = fallingTree.Tree;
        var middle = tree.Front + new Vector2(FallenMiddle * fallingTree.Side, 0f);

        particles.Scatter(ParticleStyle.Leaf, tree.Kind.Leaves, FallLeafCount, middle, FallenHalfWidth * 0.5f, new Vector2(FallenHalfLength, FallenHalfWidth));

        foreach (var stack in tree.Kind.Yield)
            drops.Scatter(stack, tree.Front + new Vector2(LogDistance * fallingTree.Side, 0f), LogSpread);
    }
}
