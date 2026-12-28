using System;
using System.Linq;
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
    // How far from the feet things can be hit and picked.
    private const float SwingReach = 32f;
    private const float GatherReach = 20f;

    // How far from the feet the middle of a tile can be to till it, to mow around it or to place something on it.
    private const float TillReach = 48f;
    private const float MowReach = 48f;
    private const float PlaceReach = 88f;

    // Tiles around the aim that a scythe clears with one sweep, and how many of them give a bunch of grass.
    private static readonly Point MownSize = new(3, 3);
    private const int MownTilesPerBunch = 3;

    // How far in front of the feet grass is pulled.
    private const float GrassDistance = 9f;

    private const int GrassBladeCount = 12;
    private const int MownBladeCount = 46;
    private const int SoilClodCount = 16;

    private static readonly Color[] GrassBlades = [new(92, 160, 118), new(126, 190, 140), new(206, 234, 170)];

    // Where the last click aimed the item, until the hands are free to use it.
    private Vector2? _clickAim;

    // The thing that the last click was on, until the hands are free to use it.
    private Structure _touched;

    // Whether the next thing is placed along the screen, and the tile where the fence around it has decided on that.
    private bool _isTurned;
    private Point? _planTile;

    /// <summary>The nearest thing that can be picked with bare hands.</summary>
    public Prop? Gatherable { get; private set; }

    /// <summary>What the item in the hands would be used on. Nothing if it is not used on tiles.</summary>
    public TileTarget? TileTarget { get; private set; }

    /// <summary>The thing in the hands as it would stand under the pointer, or nothing.</summary>
    public Structure Plan { get; private set; }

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
        var touchable = pointer is { } spot ? structures.FindTouchable(hero, spot) : null;

        // Behind a fireplace something can still be built, though its flames are over the place.
        if (item is { IsPlaceable: true } && touchable is not null && !touchable.Area.Contains(pointer.Value))
            touchable = null;

        structures.Highlight(touchable);

        if (touchable is not null && isTouchPressed)
            _touched = touchable;

        // Any item but the one that takes the thing apart leaves the click to the thing.
        if (touchable is not null && item?.Breaks != touchable.Kind.Material)
        {
            if (isUsePressed)
                _touched = touchable;

            (pointer, isUsePressed, isUseDown) = (null, false, false);
        }

        Gatherable = forest.FindGatherable(hero.Feet, GatherReach);
        PlanPlacing(item, pointer);
        TileTarget = item is { NeedsTile: true } && pointer is { } point ? FindTiles(item, point) : null;
        Plan = item is { IsPlaceable: true } && TileTarget is { } tiles ? structures.Plan(item, tiles.Area, _isTurned) : null;

        if (item is null or { IsTool: false, IsPlaceable: false, IsFood: false })
            _clickAim = null;
        else if (isUsePressed)
            _clickAim = pointer;

        if (hero.IsSitting)
            LeaveSeat(isUsePressed || PhysicalKeyboard.IsKeyPressed(Key.F));

        if (!hero.IsReady)
            return;

        if (_touched is not null)
            Touch();
        else if (PhysicalKeyboard.IsKeyDown(Key.F))
            Gather();
        else if (item is { IsFood: true } && _clickAim is not null)
            Eat(item);
        else if (item is { IsTool: true } && (_clickAim ?? (isUseDown ? pointer : null)) is { } aim)
            Swing(item, aim);
        else if (item is { IsPlaceable: true } && (_clickAim ?? (isUseDown ? pointer : null)) is { } place)
            Place(item, place);
    }

    /// <summary>Forgets everything the hands were going to do.</summary>
    private void LetGo()
    {
        _clickAim = null;
        _touched = null;
        Gatherable = null;
        TileTarget = null;
        Plan = null;
        structures.Highlight(null);
    }

    /// <summary>Turns the thing in the hands: the player with a key, and the fence it is brought to.</summary>
    private void PlanPlacing(Item item, Vector2? pointer)
    {
        if (item is not { Places: { CanTurn: true } kind } || pointer is not { } aim)
        {
            _planTile = null;
            return;
        }

        var tile = TileGrid.GetTile(aim);

        // Only on the way to a new tile, so the player can still change it there.
        if (tile != _planTile)
            _isTurned = structures.SuggestTurn(kind, aim) ?? _isTurned;

        _planTile = tile;

        if (PhysicalKeyboard.IsKeyPressed(Key.R))
            _isTurned = !_isTurned;
    }

    /// <summary>Gets up to do something. A click on a seat only gets the hero up from it.</summary>
    private void LeaveSeat(bool isAsked)
    {
        if (_touched is null && !isAsked)
            return;

        if (_touched is LogSeat)
            _touched = null;

        hero.GetUp();
    }

    /// <returns>Nothing if the tiles are already taken by something that the hero has placed there.</returns>
    private TileTarget? FindTiles(Item item, Vector2 aim)
    {
        if (item.CanTill && forest.FindPlant(hero.Feet, aim, SwingReach) is { } plant)
            return new TileTarget(TileGrid.GetArea(TileGrid.GetTile(plant.Root)), true);

        if (item.CanMow)
            return FindGrass(aim) is { } grass ? new TileTarget(grass, CanMow(grass)) : null;

        if (item.CanTill)
            return new TileTarget(TileGrid.GetArea(TileGrid.GetTile(aim)), CanTill(TileGrid.GetTile(aim)));

        var area = GetPlace(item, aim);

        return structures.Occupies(area) ? null : new TileTarget(area, CanPlaceOn(area));
    }

    /// <summary>Tiles around the aim that the item would take.</summary>
    private Rectangle GetPlace(Item item, Vector2 aim)
    {
        return TileGrid.GetBlock(aim, item.Places.GetSize(item.Places.CanTurn && _isTurned));
    }

    private bool CanTill(Point tile)
    {
        var area = TileGrid.GetArea(tile);

        return GetDistance(area) <= TillReach && !farmland.IsTilled(tile) && IsFree(area);
    }

    /// <summary>Tiles around the aim that one sweep would clear, or nothing if no tall grass is left there.</summary>
    private Rectangle? FindGrass(Vector2 aim)
    {
        var area = TileGrid.GetAround(TileGrid.GetTile(aim), MownSize);

        return tallGrass.StandsIn(area) ? area : null;
    }

    private bool CanMow(Rectangle area)
    {
        return GetDistance(area) <= MowReach;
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
        else if (tool.CanMow)
            Mow(tool, aim);
        else if (tool.Weapon is { } weapon && (combat.IsEnemyAt(aim) || combat.HasTarget(weapon, hero.Feet, way)))
            Fight(tool, way);
        else if (structures.Find(hero, aim, SwingReach) is { } structure)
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

        var area = GetPlace(item, aim);
        var isTurned = item.Places.CanTurn && _isTurned;

        if (!CanPlaceOn(area))
            return;

        hero.Perform(Motion.Build, Directions.Along(area.Center.ToVector2() - hero.Feet), () =>
        {
            if (!backpack.TryTake(item))
                return;

            ClearGrass(area);
            structures.Place(item, area, isTurned);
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

    private void Mow(Item scythe, Vector2 aim)
    {
        if (FindGrass(aim) is not { } area || !CanMow(area))
            return;

        var middle = area.Center.ToVector2();

        hunger.Work();
        hero.Perform(scythe.Use, Directions.Along(middle - hero.Feet), () =>
        {
            var tileCount = TileGrid.GetTiles(area).Count(mown => tallGrass.StandsIn(TileGrid.GetArea(mown)));

            tallGrass.Clear(area);
            particles.Scatter(ParticleStyle.Leaf, GrassBlades, MownBladeCount, middle, 6f, new Vector2(area.Width / 2f, 6f));
            drops.Scatter(new ItemStack(ItemCatalog.Fibre, (tileCount + MownTilesPerBunch - 1) / MownTilesPerBunch), middle, TileGrid.TileSize);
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
        _clickAim = null;

        if (hero.Food.Value == hero.Food.Max)
            return;

        // From behind it would look as if the hero just stood there.
        hero.Perform(food.Use, hero.Direction.TurnToViewer(), () =>
        {
            if (backpack.TryTake(food))
                hunger.Eat(food.Nutrition);
        });
    }

    private void Touch()
    {
        var structure = _touched;

        _touched = null;

        if (structure.TouchMotion is { } motion)
            hero.Perform(motion, Directions.Along(structure.Middle - hero.Feet), () => structure.Touch(hero, structures));
        else
            structure.Touch(hero, structures);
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
