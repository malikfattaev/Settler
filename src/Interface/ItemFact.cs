using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Settler.Items;

namespace Settler.Interface;

/// <summary>One line about what an item can do.</summary>
/// <param name="Value">Shown at the right edge, if there is something to measure.</param>
/// <param name="Share">How the value looks next to the highest one, from 0 to 1. Drawn as a bar.</param>
public record ItemFact(StatIcon Icon, string Text, string Value = null, float? Share = null, Color Color = default)
{
    // Values that fill the whole bar. They leave room for better items than the first ones.
    private const float HighestDamage = 60f;
    private const float HighestSpeed = 4f;
    private const float HighestPush = 250f;
    private const float HighestNutrition = 60f;

    /// <summary>Everything worth knowing about the item, taken from what it can do.</summary>
    public static IEnumerable<ItemFact> GetAll(Item item)
    {
        if (item.Weapon is { } weapon)
        {
            yield return new ItemFact(StatIcon.Damage, Labels.Damage, Format(weapon.Damage), weapon.Damage / HighestDamage, Palette.Health);
            yield return new ItemFact(StatIcon.Speed, Labels.Speed, Format(item.Use.Rate), item.Use.Rate / HighestSpeed, Palette.Food);
            yield return new ItemFact(StatIcon.Push, Labels.Push, Format(weapon.Push), weapon.Push / HighestPush, Palette.Push);
        }

        if (item.IsFood)
            yield return new ItemFact(StatIcon.Food, Labels.Food, $"+{item.Nutrition}", item.Nutrition / HighestNutrition, Palette.Food);

        if (item.Breaks is { } material)
            yield return new ItemFact(StatIcon.Work, Labels.GetWork(material));

        if (item.CanTill)
            yield return new ItemFact(StatIcon.Work, Labels.Tilling);

        if (item.CanMow)
            yield return new ItemFact(StatIcon.Work, Labels.Mowing);

        if (item.Places is { } structure)
        {
            yield return new ItemFact(StatIcon.Place, Labels.Size, $"{structure.Size.X}x{structure.Size.Y}");
            yield return new ItemFact(structure.Fire is null ? StatIcon.Work : StatIcon.Light, Labels.GetUse(structure.Use));
        }
    }

    private static string Format(float value)
    {
        return value.ToString("0.#", CultureInfo.InvariantCulture);
    }
}
