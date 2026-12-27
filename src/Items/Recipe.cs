using System.Linq;

namespace Settler.Items;

/// <summary>What an item is made of.</summary>
public record Recipe(ItemStack Result, params ItemStack[] Ingredients)
{
    public bool Uses(Item item)
    {
        return Ingredients.Any(ingredient => ingredient.Item == item);
    }

    public bool HasIngredients(Backpack backpack)
    {
        return Ingredients.All(ingredient => backpack.Count(ingredient.Item) >= ingredient.Count);
    }
}
