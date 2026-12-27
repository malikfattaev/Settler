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

    // A click in the middle of a swing asks for the next one.
    private bool _isSwingAsked;

    // What the hoe would tear out, if it is aimed at a plant.
    private Prop? _plant;

    /// <summary>The nearest thing that can be picked with bare hands.</summary>
    public Prop? Gatherable { get; private set; }

    /// <summary>Point whose tile the item in the hands would be used on. Nothing if the item is not used on tiles.</summary>
    public Vector2? TileAim { get; private set; }

    /// <param name="pointer">Point of the world under the pointer, or nothing if the interface is under it.</param>
    /// <param name="isUsePressed">Whether the button that uses the item went down.</param>
    /// <param name="isUseDown">Whether the button is held.</param>
    public void Update(Vector2? pointer, bool isUsePressed, bool isUseDown)
    {
        var item = backpack.Selected?.Item;

        Gatherable = forest.FindGatherable(hero.Feet, GatherReach);
        _plant = item is { CanTill: true } && pointer is { } aim ? forest.FindPlant(hero.Feet, aim, SwingReach) : null;
        TileAim = item is { NeedsTile: true } ? _plant?.Root ?? pointer : null;
        _isSwingAsked = item is { IsTool: true } && (_isSwingAsked || isUsePressed);

        if (!hero.IsReady)
            return;

        if (PhysicalKeyboard.IsKeyDown(Key.F))
            Gather();
        else if (item is { IsFood: true } && isUsePressed)
            Eat(item);
        else if (_isSwingAsked || isUseDown)
            Swing(item, pointer);
    }

    /// <summary>Whether the hoe can till the given tile or clear it of a plant, or anything else can be placed on it.</summary>
    public bool CanUseOn(Point tile)
    {
        var area = TileGrid.GetArea(tile);
        var distance = Vector2.Distance(area.Center.ToVector2(), hero.Feet);

        if (_plant is { } plant && TileGrid.GetTile(plant.Root) == tile)
            return true;

        if (forest.Occupies(area))
            return false;

        return backpack.Selected?.Item is { CanTill: true }
            ? distance <= TillReach && !farmland.IsTilled(tile)
            : distance <= PlaceReach && !hero.StandsOn(area);
    }

    private void Swing(Item item, Vector2? pointer)
    {
        _isSwingAsked = false;

        if (item is not { IsTool: true } || pointer is not { } aim)
            return;

        hunger.Work();

        if (item.CanTill && _plant is null)
            Till(item, TileGrid.GetTile(aim));
        else
            Strike(item, _plant ?? forest.FindSolid(hero, aim, SwingReach), aim);
    }

    private void Till(Item hoe, Point tile)
    {
        var area = TileGrid.GetArea(tile);
        var middle = area.Center.ToVector2();
        var isPossible = CanUseOn(tile);

        hero.Perform(hoe.Use, Directions.Along(middle - hero.Feet), () =>
        {
            if (!isPossible)
                return;

            farmland.Till(tile);
            particles.Scatter(ParticleStyle.Chip, Farmland.Clods, SoilClodCount, middle, 1f, new Vector2(TileGrid.TileSize / 2f, 1f));

            if (tallGrass.Clear(area))
                drops.Scatter(new ItemStack(ItemCatalog.Fibre, 1), middle);
        });
    }

    private void Strike(Item tool, Prop? target, Vector2 aim)
    {
        var way = target is { } prop ? prop.Root - hero.Feet : aim - hero.Center;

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
