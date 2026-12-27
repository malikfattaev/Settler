using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Settler.Items;

namespace Settler;

/// <summary>Breaks trees, rocks and stumps with tools and gives what they are made of.</summary>
public class Harvesting(Forest forest, Particles particles, Drops drops)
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

    // Blows taken by objects that still stand.
    private readonly Dictionary<Point, int> _damage = [];

    private readonly List<FallingTree> _fallingTrees = [];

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
        forest.Replace(prop);

        if (kind.HasCrown)
            _fallingTrees.Add(new FallingTree(prop, side));
        else
            Crumble(prop);
    }

    public void Update(float elapsed)
    {
        foreach (var fallingTree in _fallingTrees)
        {
            if (fallingTree.Update(elapsed))
                Land(fallingTree);
        }

        _fallingTrees.RemoveAll(fallingTree => fallingTree.IsGone);
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle visibleArea)
    {
        foreach (var fallingTree in _fallingTrees)
            fallingTree.Draw(spriteBatch, visibleArea);
    }

    public void DrawShadows(SpriteBatch spriteBatch)
    {
        foreach (var fallingTree in _fallingTrees)
            fallingTree.DrawShadow(spriteBatch);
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

    private void Land(FallingTree fallingTree)
    {
        var tree = fallingTree.Tree;
        var middle = tree.Front + new Vector2(FallenMiddle * fallingTree.Side, 0f);

        particles.Scatter(ParticleStyle.Leaf, tree.Kind.Leaves, FallLeafCount, middle, FallenHalfWidth * 0.5f, new Vector2(FallenHalfLength, FallenHalfWidth));

        foreach (var stack in tree.Kind.Yield)
            drops.Scatter(stack, tree.Front + new Vector2(LogDistance * fallingTree.Side, 0f), LogSpread);
    }
}
