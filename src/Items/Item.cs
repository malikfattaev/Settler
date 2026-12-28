namespace Settler.Items;

/// <summary>A kind of thing that can lie in the backpack.</summary>
/// <param name="Description">A line about the item for its card.</param>
/// <param name="SpriteIndex">Column of the item in the sprite sheet.</param>
/// <param name="StackSize">How many of them fit into one slot.</param>
/// <param name="Use">What the hero does with the item in the hands. Items without it can't be used.</param>
/// <param name="Breaks">What the item can break to pieces.</param>
/// <param name="Weapon">What the item does to enemies. Items without it are of no use in a fight.</param>
/// <param name="CanTill">Whether the item turns the ground into farmland.</param>
/// <param name="CanMow">Whether the item cuts tall grass.</param>
/// <param name="Places">What the item turns into on the tiles of the world. Items without it can't be placed.</param>
/// <param name="Nutrition">Food it gives when eaten. Zero for everything that is not edible.</param>
public record Item(string Name, string Description, int SpriteIndex, int StackSize = 99, Motion Use = null, Material? Breaks = null, Weapon Weapon = null, bool CanTill = false, bool CanMow = false, StructureKind Places = null, int Nutrition = 0)
{
    public bool IsFood => Nutrition > 0;

    public bool IsTool => Use is not null && !IsFood;

    public bool IsPlaceable => Places is not null;

    /// <summary>Whether the item is used on a tile and not on what stands around.</summary>
    public bool NeedsTile => CanTill || CanMow || IsPlaceable;
}
