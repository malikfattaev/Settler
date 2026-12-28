namespace Settler.Items;

/// <summary>Every item of the game.</summary>
public static class ItemCatalog
{
    public static readonly Item Log = new("Log", "Every home starts with one.", 0);
    public static readonly Item Plank = new("Plank", "Smooth and ready to build.", 1);
    public static readonly Item Stick = new("Stick", "Small, but always of use.", 2);
    public static readonly Item Stone = new("Stone", "Heavy and honest.", 3);
    public static readonly Item Fibre = new("Grass", "Twist it well and it will hold.", 4);
    public static readonly Item Rope = new("Rope", "Keeps things together.", 5);
    public static readonly Item Berries = new("Berries", "A handful of forest sugar.", 6, Use: Motion.EatBerries, Nutrition: 5);
    public static readonly Item Axe = new("Axe", "Good for trees and trouble.", 7, StackSize: 1, Use: Motion.Chop, Breaks: Material.Wood, Weapon: new Weapon(Damage: 35, Push: 100f, Reach: 34f, Arc: 120f));
    public static readonly Item Pickaxe = new("Pickaxe", "Every rock gives in to it.", 8, StackSize: 1, Use: Motion.Mine, Breaks: Material.Stone);
    public static readonly Item Torch = new("Torch", "A little sun on a stick.", 9);
    public static readonly Item Campfire = new("Campfire", "A warm light for a dark night.", 10, Places: StructureKind.Campfire);
    public static readonly Item Chest = new("Chest", "Keeps safe what you hold dear.", 11);
    public static readonly Item Crowbar = new("Crowbar", "Quick, loud and persuasive.", 12, StackSize: 1, Use: Motion.Smash, Weapon: new Weapon(Damage: 20, Push: 100f, Reach: 32f, Arc: 150f));
    public static readonly Item CannedFood = new("Canned food", "Better not look at the date.", 13, Use: Motion.EatCan, Nutrition: 40);
    public static readonly Item Hoe = new("Hoe", "Wakes the soil up.", 14, StackSize: 1, Use: Motion.Till, Breaks: Material.Plant, CanTill: true);
    public static readonly Item LogSeat = new("Log seat", "Sit down, the fire is warm.", 15, Places: StructureKind.LogSeat);
    public static readonly Item Fence = new("Fence", "Sharp on top, quiet inside.", 16, Places: StructureKind.WoodenFence);
    public static readonly Item Gate = new("Gate", "Friends come in, others wait.", 17, Places: StructureKind.WoodenGate);
    public static readonly Item Scythe = new("Scythe", "Tall grass bows to it.", 18, StackSize: 1, Use: Motion.Mow, CanMow: true);

    /// <summary>What the hero wakes up with.</summary>
    public static readonly ItemStack[] StarterKit =
    [
        new(Axe, 1),
        new(Crowbar, 1),
        new(CannedFood, 3)
    ];
}
