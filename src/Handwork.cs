using System;
using Microsoft.Xna.Framework;
using Settler.Items;

namespace Settler;

/// <summary>What the hero does with the hands: swings tools, places things, eats and gathers.</summary>
public class Handwork(
    Hero hero,
    Backpack backpack,
    Hunger hunger,
    Forest forest,
    TallGrass tallGrass,
    Farmland farmland,
    Structures structures,
    Combat combat,
    Harvesting harvesting,
    Particles particles,
    Drops drops)
{
    // How far from the feet things can be hit, picked and lit.
    private const float SwingReach = 32f;
    private const float GatherReach = 20f;
    private const float FireReach = 44f;

    // How far from the feet the middle of a tile can be to till it or to place something on it.
    private const float TillReach = 48f;
    private const float PlaceReach = 88f;

    // How far in front of the feet grass is pulled.
    private const float GrassDistance = 9f;

    private const int GrassBladeCount = 12;
    private const int SoilClodCount = 16;

    private static readonly Color[] GrassBlades = [new(92, 160, 118), new(126, 190, 140), new(206, 234, 170)];

    // Where the last click aimed the item, until the hands are free to use it.
    private Vector2? _clickAim;

    // The fire that the last click was on, until the hands are free to light it or put it out.
    private Structure _clickedFire;

    /// <summary>The nearest thing that can be picked with bare hands.</summary>
    public Prop? Gatherable { get; private set; }

    /// <summary>What the item in the hands would be used on. Nothing if it is not used on tiles.</summary>
    public TileTarget? TileTarget { get; private set; }

    /// <param name="pointer">Point of the world under the pointer, or nothing if the interface is under it.</param>
    /// <param name="isUsePressed">Whether the button that uses the item went down.</param>
    /// <param name="isUseDown">Whether the button is held.</param>
    /// <param name="isTouchPressed">Whether the button that touches things whatever is in the hands went down.</param>
    public void Update(Vector2? pointer, bool isUsePressed, bool isUseDown, bool isTouchPressed)
    {
        if (hero.IsDead)
        {
            LetGo();
            return;
        }

        var item = backpack.Selected?.Item;
        var fireplace = pointer is { } spot ? structures.FindFireplace(hero, spot, FireReach) : null;

        structures.Highlight(fireplace);

        if (fireplace is not null && isTouchPressed)
            _clickedFire = fireplace;

        // Any item but the one that takes the fireplace apart leaves the click to the fire.
        if (fireplace is not null && item?.Breaks != fireplace.Kind.Material)
        {
            if (isUsePressed)
                _clickedFire = fireplace;

            (pointer, isUsePressed, isUseDown) = (null, false, false);
        }

        Gatherable = forest.FindGatherable(hero.Feet, GatherReach);
        TileTarget = item is { NeedsTile: true } && pointer is { } point ? FindTiles(item, point) : null;

        if (item is not ({ IsTool: true } or { IsPlaceable: true }))
            _clickAim = null;
        else if (isUsePressed)
            _clickAim = pointer;

        if (!hero.IsReady)
            return;

        if (_clickedFire is not null)
            ToggleFire();
        else if (PhysicalKeyboard.IsKeyDown(Key.F))
            Gather();
        else if (item is { IsFood: true } && isUsePressed)
            Eat(item);
        else if (item is { IsTool: true } && (_clickAim ?? (isUseDown ? pointer : null)) is { } aim)
            Swing(item, aim);
        else if (item is { IsPlaceable: true } && _clickAim is { } place)
            Place(item, place);
    }

    /// <summary>Forgets everything the hands were going to do.</summary>
    private void LetGo()
    {
        _clickAim = null;
        _clickedFire = null;
        Gatherable = null;
        TileTarget = null;
        structures.Highlight(null);
    }

    private TileTarget FindTiles(Item item, Vector2 aim)
    {
        if (item.CanTill && forest.FindPlant(hero.Feet, aim, SwingReach) is { } plant)
            return new TileTarget(TileGrid.GetArea(TileGrid.GetTile(plant.Root)), true);

        var area = TileGrid.GetBlock(aim, item.Places?.Size ?? new Point(1));

        return new TileTarget(area, item.CanTill ? CanTill(TileGrid.GetTile(aim)) : CanPlaceOn(area));
    }

    private bool CanTill(Point tile)
    {
        var area = TileGrid.GetArea(tile);

        return GetDistance(area) <= TillReach && !farmland.IsTilled(tile) && IsFree(area);
    }

    private bool CanPlaceOn(Rectangle area)
    {
        return GetDistance(area) <= PlaceReach && !hero.StandsOn(area) && !farmland.Overlaps(area) && IsFree(area);
    }

    private bool IsFree(Rectangle area)
    {
        return !forest.Occupies(area) && !structures.Occupies(area);
    }

    private float GetDistance(Rectangle area)
    {
        return Vector2.Distance(area.Center.ToVector2(), hero.Feet);
    }

    private void Swing(Item tool, Vector2 aim)
    {
        _clickAim = null;

        var way = aim - hero.Center;

        // On the move the hero stops only for what is right under the pointer.
        var isExact = hero.IsMoving;

        if (tool.CanTill && forest.FindPlant(hero.Feet, aim, SwingReach) is { } plant)
            Strike(tool, plant.Root - hero.Feet, () => harvesting.Hit(plant, tool, hero.Feet));
        else if (tool.CanTill)
            Till(tool, TileGrid.GetTile(aim));
        else if (tool.Weapon is { } weapon && combat.HasTarget(weapon, hero.Feet, way))
            Fight(tool, way);
        else if (structures.Find(hero, aim, SwingReach, isExact) is { } structure)
            Strike(tool, structure.Middle - hero.Feet, () => harvesting.Hit(structure, tool, hero.Feet));
        else if (forest.FindSolid(hero, aim, SwingReach, isExact) is { } prop)
            Strike(tool, prop.Root - hero.Feet, () => harvesting.Hit(prop, tool, hero.Feet));
        else if (tool.Weapon is not null)
            Fight(tool, way);
        else
            Strike(tool, way, () => { });
    }

    private void Place(Item item, Vector2 aim)
    {
        _clickAim = null;

        var area = TileGrid.GetBlock(aim, item.Places.Size);

        if (!CanPlaceOn(area))
            return;

        hero.Perform(Motion.Gather, Directions.Along(area.Center.ToVector2() - hero.Feet), () =>
        {
            if (!backpack.TryTake(item))
                return;

            ClearGrass(area);
            structures.Place(item, area);
        });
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
            ClearGrass(area);
        });
    }

    private void ClearGrass(Rectangle area)
    {
        if (tallGrass.Clear(area))
            drops.Scatter(new ItemStack(ItemCatalog.Fibre, 1), area.Center.ToVector2());
    }

    /// <param name="way">Where the hero turns to.</param>
    /// <param name="hit">What the blow does when it lands.</param>
    private void Strike(Item tool, Vector2 way, Action hit)
    {
        hunger.Work();
        hero.Perform(tool.Use, Directions.Along(way), hit);
    }

    /// <summary>Swings a weapon without stopping.</summary>
    private void Fight(Item tool, Vector2 way)
    {
        hunger.Work();
        hero.Perform(tool.Use, Directions.Along(way), () => combat.Strike(tool.Weapon, hero.Feet, way), canMove: true);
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

    private void ToggleFire()
    {
        var fireplace = _clickedFire;

        _clickedFire = null;
        hero.Perform(Motion.Gather, Directions.Along(fireplace.Middle - hero.Feet), () => structures.ToggleFire(fireplace));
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
