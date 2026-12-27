namespace Settler.Items;

/// <summary>Every item of the game.</summary>
public static class ItemCatalog
{
    public static readonly Item Log = new("Бревно", 0);
    public static readonly Item Plank = new("Доска", 1);
    public static readonly Item Stick = new("Палка", 2);
    public static readonly Item Stone = new("Камень", 3);
    public static readonly Item Fibre = new("Трава", 4);
    public static readonly Item Rope = new("Верёвка", 5);
    public static readonly Item Berries = new("Ягоды", 6);
    public static readonly Item Axe = new("Топор", 7, StackSize: 1);
    public static readonly Item Pickaxe = new("Кирка", 8, StackSize: 1);
    public static readonly Item Torch = new("Факел", 9);
    public static readonly Item Campfire = new("Костёр", 10);
    public static readonly Item Chest = new("Сундук", 11);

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
