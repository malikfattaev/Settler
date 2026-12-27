using Microsoft.Xna.Framework;
using Settler.Items;

namespace Settler;

/// <summary>What the hero does with the hands: swings tools, eats and gathers.</summary>
public class Handwork(Hero hero, Backpack backpack, Hunger hunger, Forest forest, TallGrass tallGrass, Woodcutting woodcutting, Particles particles, Drops drops)
{
    // How far from the feet things can be hit and picked.
    private const float SwingReach = 28f;
    private const float GatherReach = 20f;

    // How far in front of the feet grass is pulled.
    private const float GrassDistance = 9f;

    private const int GrassBladeCount = 12;

    private static readonly Color[] GrassBlades = [new(92, 160, 118), new(126, 190, 140), new(206, 234, 170)];

    // A click in the middle of a swing asks for the next one.
    private bool _isSwingAsked;

    /// <summary>The nearest thing that can be picked with bare hands.</summary>
    public Prop? Gatherable { get; private set; }

    /// <param name="pointer">Point of the world under the pointer, or nothing if the interface is under it.</param>
    /// <param name="isUsePressed">Whether the button that uses the item went down.</param>
    /// <param name="isUseDown">Whether the button is held.</param>
    public void Update(Vector2? pointer, bool isUsePressed, bool isUseDown)
    {
        var item = backpack.Selected?.Item;

        Gatherable = forest.FindGatherable(hero.Feet, GatherReach);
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

    private void Swing(Item item, Vector2? pointer)
    {
        _isSwingAsked = false;

        if (item is not { IsTool: true } || pointer is not { } aim)
            return;

        var target = forest.FindSolid(hero, aim, SwingReach);
        var way = target is { } prop ? prop.Root - hero.Feet : aim - hero.Center;

        hunger.Work();
        hero.Perform(item.Use, Directions.Along(way), () =>
        {
            if (target is { } hit)
                woodcutting.Hit(hit, item.ChopPower, hero.Feet);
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
                forest.Replace(prop);
                drops.Scatter(prop.Kind.Yield.Value, prop.Front);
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
