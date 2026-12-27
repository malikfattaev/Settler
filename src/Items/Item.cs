namespace Settler.Items;

/// <summary>A kind of thing that can lie in the backpack.</summary>
/// <param name="SpriteIndex">Column of the item in the sprite sheet.</param>
/// <param name="StackSize">How many of them fit into one slot.</param>
/// <param name="Use">What the hero does with the item in the hands. Items without it can't be used.</param>
/// <param name="Breaks">What the item can break to pieces.</param>
/// <param name="CanTill">Whether the item turns the ground into farmland.</param>
/// <param name="IsPlaceable">Whether the item can stand on a tile of the world.</param>
/// <param name="Nutrition">Food it gives when eaten. Zero for everything that is not edible.</param>
public record Item(string Name, int SpriteIndex, int StackSize = 99, Motion Use = null, Material? Breaks = null, bool CanTill = false, bool IsPlaceable = false, int Nutrition = 0)
{
    public bool IsFood => Nutrition > 0;

    public bool IsTool => Use is not null && !IsFood;

    /// <summary>Whether the item is used on a tile and not on what stands around.</summary>
    public bool NeedsTile => CanTill || IsPlaceable;
}
