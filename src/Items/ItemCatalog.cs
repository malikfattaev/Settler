namespace Settler.Items;

/// <summary>Every item of the game.</summary>
public static class ItemCatalog
{
    public static readonly Item Log = new("Log", 0);
    public static readonly Item Plank = new("Plank", 1);
    public static readonly Item Stick = new("Stick", 2);
    public static readonly Item Stone = new("Stone", 3);
    public static readonly Item Fibre = new("Grass", 4);
    public static readonly Item Rope = new("Rope", 5);
    public static readonly Item Berries = new("Berries", 6, Use: Motion.EatBerries, Nutrition: 5);
    public static readonly Item Axe = new("Axe", 7, StackSize: 1, Use: Motion.Chop, Breaks: Material.Wood);
    public static readonly Item Pickaxe = new("Pickaxe", 8, StackSize: 1, Use: Motion.Mine, Breaks: Material.Stone);
    public static readonly Item Torch = new("Torch", 9, IsPlaceable: true);
    public static readonly Item Campfire = new("Campfire", 10, IsPlaceable: true);
    public static readonly Item Chest = new("Chest", 11, IsPlaceable: true);
    public static readonly Item Crowbar = new("Crowbar", 12, StackSize: 1, Use: Motion.Smash);
    public static readonly Item CannedFood = new("Canned food", 13, Use: Motion.EatCan, Nutrition: 40);
    public static readonly Item Hoe = new("Hoe", 14, StackSize: 1, Use: Motion.Till, Breaks: Material.Plant, CanTill: true);

    /// <summary>What the hero wakes up with.</summary>
    public static readonly ItemStack[] StarterKit =
    [
        new(Axe, 1),
        new(Crowbar, 1),
        new(CannedFood, 3)
    ];
}
