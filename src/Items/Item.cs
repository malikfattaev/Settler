namespace Settler.Items;

/// <summary>A kind of thing that can lie in the backpack.</summary>
/// <param name="SpriteIndex">Column of the item in the sprite sheet.</param>
/// <param name="StackSize">How many of them fit into one slot.</param>
/// <param name="Use">What the hero does with the item in the hands. Items without it can't be used.</param>
/// <param name="ChopPower">Damage a blow does to wood.</param>
/// <param name="Nutrition">Food it gives when eaten. Zero for everything that is not edible.</param>
public record Item(string Name, int SpriteIndex, int StackSize = 99, Motion Use = null, int ChopPower = 0, int Nutrition = 0)
{
    public bool IsFood => Nutrition > 0;

    public bool IsTool => Use is not null && !IsFood;
}
