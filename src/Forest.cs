using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>Trees, bushes, rocks and stumps scattered over the world, at most one per grid cell. Bushes sway when walked through, the rest is solid.</summary>
public class Forest
{
    // Size of dense and sparse areas, and of groves where one kind of tree prevails.
    private const float AreaSize = 420f;
    private const float AreaDetailSize = 130f;
    private const float AreaDetailWeight = 0.3f;
    private const float GroveSize = 340f;
    private const float GroveMixing = 0.3f;

    // Chance of a cell to hold a tree in the open and in the thick of the forest, or something low otherwise.
    private const float MinTreeChance = 0.05f;
    private const float MaxTreeChance = 0.5f;
    private const float LowPropChance = 0.45f;

    // The hero wakes up in the middle of a small glade.
    private const float GladeRadius = 85f;

    // Low objects would drown in tall grass growing right in front of them.
    private const float GrassClearance = 14f;

    // Trees fade to this opacity while their crowns hide the hero.
    private const float FadedOpacity = 0.65f;

    // In opacity per second.
    private const float FadeSpeed = 3.5f;

    private const int CollisionPasses = 4;
    private const float ContactTolerance = 0.001f;

    private static readonly Point CellSize = new(80, 60);
    private static readonly Vector2 MaxScatter = new(26, 18);

    // How far sprites and their shadows reach from the root.
    private static readonly Point ReachBefore = new(180, 110);
    private static readonly Point ReachAfter = new(70, 240);

    // Half size of the area around the feet where bushes are touched.
    private static readonly Vector2 TouchReach = new(30, 18);

    private readonly PropKind[] _trees;
    private readonly PropKind[] _lowProps;

    // Only trees that are not fully opaque.
    private readonly Dictionary<Point, float> _fadedTrees = new();

    private readonly Sway _sway = new(TouchReach);

    public Forest(ContentManager content)
    {
        _trees =
        [
            new PropKind(content.Load<Texture2D>("Nature/Pine"), 112, new Vector2(9, 5), new Rectangle(12, 30, 88, 176)),
            new PropKind(content.Load<Texture2D>("Nature/Oak"), 136, new Vector2(11, 5), new Rectangle(18, 14, 100, 120)),
            new PropKind(content.Load<Texture2D>("Nature/Birch"), 104, new Vector2(7, 4), new Rectangle(16, 12, 72, 134))
        ];
        _lowProps =
        [
            new PropKind(content.Load<Texture2D>("Nature/Bush"), 60, new Vector2(18, 6), maxLean: 8),
            new PropKind(content.Load<Texture2D>("Nature/Rock"), 60, new Vector2(18, 7)),
            new PropKind(content.Load<Texture2D>("Nature/Stump"), 44, new Vector2(11, 6))
        ];
    }

    // Kept apart from the seeds of the tall grass.
    private enum Seed
    {
        Area = 100,
        AreaDetail,
        Grove,
        Tree,
        LowProp,
        Kind,
        Variant,
        ScatterX,
        ScatterY
    }

    /// <summary>How far the trees that hide the hero have faded, from 0 when nothing hides them to 1.</summary>
    public float HeroCover => _fadedTrees.Values.Select(opacity => (1f - opacity) / (1f - FadedOpacity)).DefaultIfEmpty().Max();

    public void Update(float elapsed, Hero hero)
    {
        var bushes = GetProps(new Rectangle(hero.Feet.ToPoint(), Point.Zero)).Where(prop => !prop.Kind.IsSolid);

        _sway.Update(elapsed, hero.Feet, hero.Speed, bushes.Select(prop => (prop.Cell, prop.Root)));
        FadeCrowns(elapsed, hero.Body, hero.Depth);
    }

    /// <summary>Moves a body out of solid objects and takes away the speed it had towards them, so it slides along.</summary>
    /// <returns>False if the body is squeezed and there is no free place right next to it.</returns>
    public bool TryPushOut(ref Vector2 position, ref Vector2 velocity, Vector2 bodyFootprint)
    {
        for (var pass = 0; pass < CollisionPasses; pass++)
        {
            var isFree = true;

            foreach (var prop in GetProps(new Rectangle(position.ToPoint(), Point.Zero)))
            {
                if (!prop.Kind.IsSolid)
                    continue;

                var radii = prop.Kind.Footprint + bodyFootprint;
                var offset = (position - prop.Root) / radii;
                var distance = offset.Length();

                if (distance is 0f or >= 1f - ContactTolerance)
                    continue;

                // The shortest way out of the ellipse. A longer one would drag a body that just leans on it.
                var slope = offset / distance / radii;
                var normal = Vector2.Normalize(slope);

                position += normal * (1f - distance) / slope.Length();
                velocity -= normal * MathF.Min(Vector2.Dot(velocity, normal), 0f);
                isFree = false;
            }

            if (isFree)
                return true;
        }

        return false;
    }

    /// <summary>Whether something grows or lies on the given area of the ground.</summary>
    public bool Occupies(Rectangle area)
    {
        return GetProps(area).Any(prop => Oval.Overlaps(prop.Root, prop.Kind.Footprint, area));
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle visibleArea)
    {
        foreach (var prop in GetProps(visibleArea))
        {
            var color = Color.White * _fadedTrees.GetValueOrDefault(prop.Cell, 1f);

            prop.Kind.Draw(spriteBatch, prop.Root, prop.Variant, _sway.GetLean(prop.Cell), color, DepthOrder.At(prop.Front, visibleArea));
        }
    }

    public void DrawShadows(SpriteBatch spriteBatch, Rectangle visibleArea)
    {
        foreach (var prop in GetProps(visibleArea))
            prop.Kind.Draw(spriteBatch, Shadows.GetSource(prop.Root), prop.Variant, _sway.GetLean(prop.Cell), Color.Black, 0f);
    }

    private static bool Hides(Prop prop, Rectangle body, float depth)
    {
        return prop.Front.Y > depth && prop.Kind.Covers(body, prop.Root);
    }

    private static float GetRandom(Point cell, Seed seed)
    {
        return Noise.At(cell.X, cell.Y, (int)seed);
    }

    /// <summary>Fades the trees whose crowns hide somebody standing at the given depth.</summary>
    private void FadeCrowns(float elapsed, Rectangle body, float depth)
    {
        var hiding = GetProps(body).Where(prop => Hides(prop, body, depth)).Select(prop => prop.Cell).ToHashSet();

        foreach (var cell in hiding)
            _fadedTrees.TryAdd(cell, 1f);

        foreach (var (cell, opacity) in _fadedTrees)
        {
            var target = hiding.Contains(cell) ? FadedOpacity : 1f;
            var maxChange = FadeSpeed * elapsed;
            var newOpacity = opacity + Math.Clamp(target - opacity, -maxChange, maxChange);

            if (newOpacity < 1f)
                _fadedTrees[cell] = newOpacity;
            else
                _fadedTrees.Remove(cell);
        }
    }

    /// <summary>Everything that stands in the area or reaches it with its crown or shadow.</summary>
    private IEnumerable<Prop> GetProps(Rectangle area)
    {
        var min = (area.Location - ReachBefore).ToVector2() - MaxScatter;
        var max = (area.Location + area.Size + ReachAfter).ToVector2() + MaxScatter;
        var first = Vector2.Floor(min / CellSize.ToVector2()).ToPoint();
        var last = Vector2.Floor(max / CellSize.ToVector2()).ToPoint();

        for (var row = first.Y; row <= last.Y; row++)
        {
            for (var column = first.X; column <= last.X; column++)
            {
                if (GetProp(new Point(column, row)) is { } prop)
                    yield return prop;
            }
        }
    }

    private Prop? GetProp(Point cell)
    {
        var scatter = new Vector2(GetRandom(cell, Seed.ScatterX) - 0.5f, GetRandom(cell, Seed.ScatterY) - 0.5f);
        var root = Vector2.Round((cell * CellSize).ToVector2() + scatter * 2f * MaxScatter);

        if (root.Length() < GladeRadius)
            return null;

        PropKind kind;

        if (GetRandom(cell, Seed.Tree) < GetTreeChance(root))
            kind = PickTree(cell, root);
        else if (GetRandom(cell, Seed.LowProp) < LowPropChance && IsClearOfGrass(root))
            kind = Pick(_lowProps, GetRandom(cell, Seed.Kind));
        else
            return null;

        return new Prop(cell, kind, (int)(GetRandom(cell, Seed.Variant) * kind.VariantCount), root);
    }

    private static float GetTreeChance(Vector2 position)
    {
        var density = MathHelper.Lerp(
            Noise.Smooth(position, AreaSize, (int)Seed.Area),
            Noise.Smooth(position, AreaDetailSize, (int)Seed.AreaDetail),
            AreaDetailWeight);

        return MathHelper.SmoothStep(MinTreeChance, MaxTreeChance, density);
    }

    private PropKind PickTree(Point cell, Vector2 position)
    {
        var grove = MathHelper.Lerp(
            Noise.Smooth(position, GroveSize, (int)Seed.Grove),
            GetRandom(cell, Seed.Kind),
            GroveMixing);

        return Pick(_trees, grove);
    }

    private static PropKind Pick(PropKind[] kinds, float value)
    {
        return kinds[(int)(value * kinds.Length)];
    }

    private static bool IsClearOfGrass(Vector2 root)
    {
        return !TallGrass.GrowsAt(root) && !TallGrass.GrowsAt(root + new Vector2(0f, GrassClearance));
    }

    private readonly record struct Prop(Point Cell, PropKind Kind, int Variant, Vector2 Root)
    {
        /// <summary>Point of the object nearest to the viewer.</summary>
        public Vector2 Front => Root + new Vector2(0f, Kind.Footprint.Y);
    }
}
