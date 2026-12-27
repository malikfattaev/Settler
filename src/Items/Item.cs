namespace Settler.Items;

/// <summary>A kind of thing that can lie in the backpack.</summary>
/// <param name="SpriteIndex">Column of the item in the sprite sheet.</param>
/// <param name="StackSize">How many of them fit into one slot.</param>
public record Item(string Name, int SpriteIndex, int StackSize = 99);
