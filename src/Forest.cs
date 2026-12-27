using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>Trees, bushes, rocks and smaller things scattered over the world, at most one per grid cell. Bushes sway when walked through, trees shake when hit.</summary>
public class Forest
{
    // Size of dense and sparse areas, and of groves where one kind of tree prevails.
    private const float AreaSize = 420f;
    private const float AreaDetailSize = 130f;
    private const float AreaDetailWeight = 0.3f;
    private const float GroveSize = 340f;
    private const float GroveMixing = 0.3f;

    // Chance of a cell to hold a tree in the open and in the thick of the forest, something low otherwise, or at least some litter.
    private const float MinTreeChance = 0.05f;
    private const float MaxTreeChance = 0.5f;
    private const float LowPropChance = 0.45f;
    private const float LitterChance = 0.4f;

    // The hero wakes up in the middle of a small glade.
    private const float GladeRadius = 85f;

    // Low objects would drown in tall grass growing right in front of them.
    private const float GrassClearance = 14f;

    // Trees fade to this opacity while their crowns hide the hero.
    private const float FadedOpacity = 0.65f;

    // In opacity per second.
    private const float FadeSpeed = 3.5f;

    // How strongly a blow shakes a tree, and its turn when the spring is out by one, in radians.
    private const float ShakePush = 13f;
    private const float ShakeAngle = 0.018f;

    // Low objects are too short to swing, so they jolt from side to side, fast. The spring is out by that many pixels.
    private const float JoltPush = 230f;
    private const float JoltStiffness = 1800f;
    private const float JoltDamping = 10f;

    // The ground is seen at an angle, so distances up and down the screen look shorter than they are.
    private const float DepthStretch = 1.6f;

    // How far from the aim, as a cosine, an object can be to be hit.
    private const float AimPrecision = 0.6f;

    private const int CollisionPasses = 4;
    private const float ContactTolerance = 0.001f;

    private static readonly Point CellSize = new(80, 60);
    private static readonly Vector2 MaxScatter = new(26, 18);

    // How far sprites and their shadows reach from the root.
    private static readonly Point ReachBefore = new(180, 110);
    private static readonly Point ReachAfter = new(70, 240);

    // Half size of the area around the feet where bushes are touched.
    private static readonly Vector2 TouchReach = new(30, 18);

    private readonly PropCatalog _catalog;

    // What stands in the cells changed by the hero, or nothing.
    private readonly Dictionary<Point, Prop?> _changes = new();

    // Only trees that are not fully opaque.
    private readonly Dictionary<Point, float> _fadedTrees = new();

    // Only objects that still shake after a blow.
    private readonly Dictionary<Point, Spring> _shaken = new();

    private readonly Sway _sway = new(TouchReach);

    public Forest(ContentManager content)
    {
        _catalog = new PropCatalog(content);
    }

    // Kept apart from the seeds of the tall grass.
    private enum Seed
    {
        Area = 100,
        AreaDetail,
        Grove,
        Tree,
        LowProp,
        Litter,
        Kind,
        Variant,
        ScatterX,
        ScatterY
    }

    /// <summary>How far the trees that hide the hero have faded, from 0 when nothing hides them to 1.</summary>
    public float HeroCover => _fadedTrees.Values.Select(opacity => (1f - opacity) / (1f - FadedOpacity)).DefaultIfEmpty().Max();

    public void Update(float elapsed, Hero hero)
    {
        var bushes = GetProps(new Rectangle(hero.Feet.ToPoint(), Point.Zero)).Where(prop => prop.Kind.CanSway);

        _sway.Update(elapsed, hero.Feet, hero.Speed, bushes.Select(prop => (prop.Cell, prop.Root)));
        FadeCrowns(elapsed, hero.Body, hero.Depth);

        foreach (var (cell, spring) in _shaken)
        {
            spring.Update(0f, elapsed);

            if (spring.IsAtRest)
                _shaken.Remove(cell);
        }
    }

    /// <summary>The solid object a blow lands on: within reach and in the direction of the aim, or right under it.</summary>
    /// <param name="aim">Point of the world the hero aims at.</param>
    public Prop? FindSolid(Hero hero, Vector2 aim, float reach)
    {
        return GetPropsNear(hero.Feet, reach)
            .Where(prop => prop.Kind.IsSolid && (prop.Kind.Contains(aim, prop.Root) || IsAimedAt(prop, hero, aim)))
            .OrderBy(prop => Vector2.Distance(prop.Root, aim))
            .Cast<Prop?>()
            .FirstOrDefault();
    }

    /// <summary>The plant the aim points at: at its picture or at the tile it grows on.</summary>
    public Prop? FindPlant(Vector2 feet, Vector2 aim, float reach)
    {
        var tile = TileGrid.GetArea(TileGrid.GetTile(aim));

        return GetPropsNear(feet, reach)
            .Where(prop => prop.Kind.Material == Material.Plant)
            .Where(prop => prop.Kind.Contains(aim, prop.Root) || Oval.Overlaps(prop.Root, prop.Kind.Footprint, tile))
            .OrderBy(prop => Vector2.Distance(prop.Root, aim))
            .Cast<Prop?>()
            .FirstOrDefault();
    }

    /// <summary>The nearest thing that can be taken with bare hands.</summary>
    public Prop? FindGatherable(Vector2 feet, float reach)
    {
        return GetPropsNear(feet, reach)
            .Where(prop => prop.Kind.IsGatherable)
            .OrderBy(prop => GetGap(prop, feet))
            .Cast<Prop?>()
            .FirstOrDefault();
    }

    /// <param name="remains">What stays in place of the object, or nothing.</param>
    public void Replace(Prop prop, PropKind remains)
    {
        _changes[prop.Cell] = remains is null ? null : prop with { Kind = remains };
        _shaken.Remove(prop.Cell);
    }

    /// <param name="side">-1 to push the object to the left, 1 to the right.</param>
    public void Shake(Prop prop, int side)
    {
        var isTall = prop.Kind.HasCrown;

        _shaken.TryAdd(prop.Cell, isTall ? new Spring() : new Spring(JoltStiffness, JoltDamping));
        _shaken[prop.Cell].Push((isTall ? ShakePush : JoltPush) * side);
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

            Draw(spriteBatch, prop, prop.Root, color, DepthOrder.At(prop.Front, visibleArea));
        }
    }

    public void DrawShadows(SpriteBatch spriteBatch, Rectangle visibleArea)
    {
        foreach (var prop in GetProps(visibleArea))
            Draw(spriteBatch, prop, Shadows.GetSource(prop.Root), Color.Black, 0f);
    }

    private void Draw(SpriteBatch spriteBatch, Prop prop, Vector2 position, Color color, float layerDepth)
    {
        var shake = _shaken.TryGetValue(prop.Cell, out var spring) ? spring.Value : 0f;
        var angle = prop.Kind.HasCrown ? shake * ShakeAngle : 0f;
        var jolt = prop.Kind.HasCrown ? Vector2.Zero : new Vector2(shake, 0f);

        prop.Kind.Draw(spriteBatch, position + jolt, prop.Variant, _sway.GetLean(prop.Cell), angle, color, layerDepth);
    }

    /// <summary>Distance over the ground from the feet to the edge of the object.</summary>
    private static float GetGap(Prop prop, Vector2 feet)
    {
        return ((prop.Root - feet) * new Vector2(1f, DepthStretch)).Length() - prop.Kind.Footprint.X;
    }

    /// <summary>Whether the aim is on the side of the object, seen from the body or from the feet of the hero.</summary>
    private static bool IsAimedAt(Prop prop, Hero hero, Vector2 aim)
    {
        var wayToProp = prop.Root - hero.Feet;

        return IsAlong(aim - hero.Center) || IsAlong(aim - hero.Feet);

        bool IsAlong(Vector2 wayToAim) => Vector2.Dot(wayToAim, wayToProp) >= AimPrecision * wayToAim.Length() * wayToProp.Length();
    }

    private IEnumerable<Prop> GetPropsNear(Vector2 feet, float reach)
    {
        return GetProps(new Rectangle(feet.ToPoint(), Point.Zero)).Where(prop => GetGap(prop, feet) <= reach);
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
        return _changes.TryGetValue(cell, out var prop) ? prop : Generate(cell);
    }

    /// <summary>What grows in the cell of the untouched world.</summary>
    private Prop? Generate(Point cell)
    {
        var scatter = new Vector2(GetRandom(cell, Seed.ScatterX) - 0.5f, GetRandom(cell, Seed.ScatterY) - 0.5f);
        var root = Vector2.Round((cell * CellSize).ToVector2() + scatter * 2f * MaxScatter);

        if (root.Length() < GladeRadius)
            return null;

        PropKind kind;

        if (GetRandom(cell, Seed.Tree) < GetTreeChance(root))
            kind = PickTree(cell, root);
        else if (!IsClearOfGrass(root))
            return null;
        else if (GetRandom(cell, Seed.LowProp) < LowPropChance)
            kind = Pick(_catalog.LowProps, GetRandom(cell, Seed.Kind));
        else if (GetRandom(cell, Seed.Litter) < LitterChance)
            kind = Pick(_catalog.Litter, GetRandom(cell, Seed.Kind));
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

        return Pick(_catalog.Trees, grove);
    }

    private static PropKind Pick(PropKind[] kinds, float value)
    {
        return kinds[(int)(value * kinds.Length)];
    }

    private static bool IsClearOfGrass(Vector2 root)
    {
        return !TallGrass.GrowsAt(root) && !TallGrass.GrowsAt(root + new Vector2(0f, GrassClearance));
    }
}
