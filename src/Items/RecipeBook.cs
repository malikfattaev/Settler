namespace Settler.Items;

/// <summary>Everything the hero knows how to craft.</summary>
public static class RecipeBook
{
    public static readonly Recipe[] Recipes =
    [
        new(new(ItemCatalog.Plank, 4), new ItemStack(ItemCatalog.Log, 1)),
        new(new(ItemCatalog.Stick, 4), new ItemStack(ItemCatalog.Plank, 2)),
        new(new(ItemCatalog.Rope, 1), new ItemStack(ItemCatalog.Fibre, 3)),
        new(new(ItemCatalog.Axe, 1), new ItemStack(ItemCatalog.Stick, 2), new ItemStack(ItemCatalog.Stone, 3), new ItemStack(ItemCatalog.Rope, 1)),
        new(new(ItemCatalog.Pickaxe, 1), new ItemStack(ItemCatalog.Stick, 2), new ItemStack(ItemCatalog.Stone, 4), new ItemStack(ItemCatalog.Rope, 1)),
        new(new(ItemCatalog.Hoe, 1), new ItemStack(ItemCatalog.Stick, 2), new ItemStack(ItemCatalog.Stone, 2), new ItemStack(ItemCatalog.Rope, 1)),
        new(new(ItemCatalog.Scythe, 1), new ItemStack(ItemCatalog.Stick, 3), new ItemStack(ItemCatalog.Stone, 3), new ItemStack(ItemCatalog.Rope, 1)),
        new(new(ItemCatalog.Torch, 2), new ItemStack(ItemCatalog.Stick, 1), new ItemStack(ItemCatalog.Fibre, 2)),
        new(new(ItemCatalog.Campfire, 1), new ItemStack(ItemCatalog.Log, 3), new ItemStack(ItemCatalog.Stone, 5)),
        new(new(ItemCatalog.LogSeat, 1), new ItemStack(ItemCatalog.Log, 2)),
        new(new(ItemCatalog.Fence, 6), new ItemStack(ItemCatalog.Log, 2), new ItemStack(ItemCatalog.Rope, 1)),
        new(new(ItemCatalog.Gate, 1), new ItemStack(ItemCatalog.Log, 2), new ItemStack(ItemCatalog.Plank, 8), new ItemStack(ItemCatalog.Rope, 2)),
        new(new(ItemCatalog.Chest, 1), new ItemStack(ItemCatalog.Plank, 8), new ItemStack(ItemCatalog.Rope, 1))
    ];
}
