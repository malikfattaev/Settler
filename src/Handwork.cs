using Microsoft.Xna.Framework;
using Settler.Items;

namespace Settler;

/// <summary>What the hero does with the hands: swings tools, eats and gathers.</summary>
public class Handwork(
    Hero hero,
    Backpack backpack,
    Hunger hunger,
    Forest forest,
    TallGrass tallGrass,
    Farmland farmland,
    Harvesting harvesting,
    Particles particles,
    Drops drops)
{
    // How far from the feet things can be hit and picked.
    private const float SwingReach = 28f;
    private const float GatherReach = 20f;

    // How far from the feet the middle of a tile can be to till it or to place something on it.
    private const float TillReach = 48f;
    private const float PlaceReach = 88f;

    // How far in front of the feet grass is pulled.
    private const float GrassDistance = 9f;

    private const int GrassBladeCount = 12;
    private const int SoilClodCount = 16;

    private static readonly Color[] GrassBlades = [new(92, 160, 118), new(126, 190, 140), new(206, 234, 170)];

    // Where the last click aimed the tool, until the hands are free to swing it.
    private Vector2? _clickAim;

    /// <summary>The nearest thing that can be picked with bare hands.</summary>
    public Prop? Gatherable { get; private set; }

    /// <summary>What the item in the hands would be used on. Nothing if it is not used on tiles.</summary>
    public TileTarget? TileTarget { get; private set; }

    /// <param name="pointer">Point of the world under the pointer, or nothing if the interface is under it.</param>
    /// <param name="isUsePressed">Whether the button that uses the item went down.</param>
    /// <param name="isUseDown">Whether the button is held.</param>
    public void Update(Vector2? pointer, bool isUsePressed, bool isUseDown)
    {
        var item = backpack.Selected?.Item;

        Gatherable = forest.FindGatherable(hero.Feet, GatherReach);
        TileTarget = item is { NeedsTile: true } && pointer is { } point ? FindTiles(item, point) : null;

        if (item is not { IsTool: true })
            _clickAim = null;
        else if (isUsePressed)
            _clickAim = pointer;

        if (!hero.IsReady)
            return;

        if (PhysicalKeyboard.IsKeyDown(Key.F))
            Gather();
        else if (item is { IsFood: true } && isUsePressed)
            Eat(item);
        else if (item is { IsTool: true } && (_clickAim ?? (isUseDown ? pointer : null)) is { } aim)
            Swing(item, aim);
    }

    private TileTarget FindTiles(Item item, Vector2 aim)
    {
        if (item.CanTill && forest.FindPlant(hero.Feet, aim, SwingReach) is { } plant)
            return new TileTarget(TileGrid.GetArea(TileGrid.GetTile(plant.Root)), true);

        var tile = TileGrid.GetTile(aim);

        return new TileTarget(TileGrid.GetArea(tile), item.CanTill ? CanTill(tile) : CanPlaceOn(tile));
    }

    private bool CanTill(Point tile)
    {
        var area = TileGrid.GetArea(tile);

        return GetDistance(area) <= TillReach && !farmland.IsTilled(tile) && !forest.Occupies(area);
    }

    private bool CanPlaceOn(Point tile)
    {
        var area = TileGrid.GetArea(tile);

        return GetDistance(area) <= PlaceReach && !hero.StandsOn(area) && !forest.Occupies(area);
    }

    private float GetDistance(Rectangle area)
    {
        return Vector2.Distance(area.Center.ToVector2(), hero.Feet);
    }

    private void Swing(Item tool, Vector2 aim)
    {
        _clickAim = null;

        if (!tool.CanTill)
            Strike(tool, forest.FindSolid(hero, aim, SwingReach), aim);
        else if (forest.FindPlant(hero.Feet, aim, SwingReach) is { } plant)
            Strike(tool, plant, aim);
        else
            Till(tool, TileGrid.GetTile(aim));
    }

    private void Till(Item hoe, Point tile)
    {
        // An empty swing would only keep the hands busy while the mouse is already on the next tile.
        if (!CanTill(tile))
            return;

        var area = TileGrid.GetArea(tile);
        var middle = area.Center.ToVector2();

        hunger.Work();
        hero.Perform(hoe.Use, Directions.Along(middle - hero.Feet), () =>
        {
            farmland.Till(tile);
            particles.Scatter(ParticleStyle.Chip, Farmland.Clods, SoilClodCount, middle, 1f, new Vector2(TileGrid.TileSize / 2f, 1f));

            if (tallGrass.Clear(area))
                drops.Scatter(new ItemStack(ItemCatalog.Fibre, 1), middle);
        });
    }

    private void Strike(Item tool, Prop? target, Vector2 aim)
    {
        var way = target is { } prop ? prop.Root - hero.Feet : aim - hero.Center;

        hunger.Work();
        hero.Perform(tool.Use, Directions.Along(way), () =>
        {
            if (target is { } hit)
                harvesting.Hit(hit, tool, hero.Feet);
        });
    }

    private void Eat(Item food)
    {
        if (hero.Food.Value == hero.Food.Max)
            return;

        // From behind it would look as if the hero just stood there.
        hero.Perform(food.Use, hero.Direction.TurnToViewer(), () =>
        {
            if (backpack.TryTake(food))
                hunger.Eat(food.Nutrition);
        });
    }

    private void Gather()
    {
        if (Gatherable is { } prop)
        {
            hero.Perform(Motion.Gather, Directions.Along(prop.Root - hero.Feet), () =>
            {
                forest.Replace(prop, prop.Kind.Picked);

                foreach (var stack in prop.Kind.Pickings)
                    drops.Scatter(stack, prop.Front);
            });

            return;
        }

        var spot = hero.Feet + hero.Direction.ToVector() * GrassDistance;

        if (!tallGrass.CanPull(spot))
            return;

        hero.Perform(Motion.Gather, hero.Direction, () =>
        {
            tallGrass.Pull(spot);
            particles.Scatter(ParticleStyle.Leaf, GrassBlades, GrassBladeCount, spot, 6f, new Vector2(10f, 5f));
            drops.Scatter(new ItemStack(ItemCatalog.Fibre, 1), spot);
        });
    }
}
