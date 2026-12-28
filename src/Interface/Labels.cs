using Settler.Items;

namespace Settler.Interface;

/// <summary>Texts of the interface, kept together to be translated later.</summary>
public static class Labels
{
    public const string Backpack = "Backpack";
    public const string Crafting = "Crafting";
    public const string NoRoom = "No room in the backpack";

    public const string AllRecipes = "All";
    public const string AvailableRecipes = "Available";
    public const string MissingRecipes = "Missing";
    public const string NoRecipes = "Nothing here yet";

    public const string TileHighlight = "Tile highlight";
    public const string Cursor = "Cursor";
    public const string On = "on";
    public const string Off = "off";

    public const string Health = "Health";
    public const string Food = "Food";

    public const string Death = "You died";

    public const string Damage = "Damage";
    public const string Speed = "Speed";
    public const string Push = "Push";
    public const string Tilling = "Tills the soil";
    public const string Mowing = "Cuts tall grass";
    public const string Size = "Size";
    public const string Makes = "Makes";

    /// <summary>What a tool does to things made of the material.</summary>
    public static string GetWork(Material material)
    {
        return material switch
        {
            Material.Wood => "Cuts wood",
            Material.Stone => "Breaks stone",
            Material.Plant => "Clears bushes",
            _ => null
        };
    }

    /// <summary>What a placed thing is good for.</summary>
    public static string GetUse(StructureUse use)
    {
        return use switch
        {
            StructureUse.Fireplace => "Gives light",
            StructureUse.Seat => "Good to sit on",
            StructureUse.Fence => "Keeps zombies out",
            StructureUse.Gate => "Opens and closes",
            _ => null
        };
    }

    /// <param name="isMaterial">Whether something is made of the item.</param>
    /// <returns>Nothing if there is no use for the item yet.</returns>
    public static string GetKind(Item item, bool isMaterial)
    {
        return item switch
        {
            { Weapon: not null, Breaks: not null } => "Weapon and tool",
            { Weapon: not null } => "Weapon",
            { IsTool: true } => "Tool",
            { IsFood: true } => "Food",
            { IsPlaceable: true } => "For the camp",
            _ => isMaterial ? "Material" : null
        };
    }
}
