namespace Settler.Items;

/// <summary>Several items of one kind.</summary>
public readonly record struct ItemStack(Item Item, int Count);
