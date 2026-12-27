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
    public static readonly Item Berries = new("Berries", 6);
    public static readonly Item Axe = new("Axe", 7, StackSize: 1);
    public static readonly Item Pickaxe = new("Pickaxe", 8, StackSize: 1);
    public static readonly Item Torch = new("Torch", 9);
    public static readonly Item Campfire = new("Campfire", 10);
    public static readonly Item Chest = new("Chest", 11);

    /// <summary>What the hero wakes up with.</summary>
    public static readonly ItemStack[] StarterKit =
    [
        new(Log, 5),
        new(Stick, 6),
        new(Stone, 9),
        new(Fibre, 8),
        new(Berries, 4)
    ];
}
