namespace Settler.Items;

/// <summary>What an item does to enemies. One blow hits everybody in front of the hero.</summary>
/// <param name="Damage">Health it takes away.</param>
/// <param name="Push">Speed the enemies are thrown back with, in pixels per second.</param>
/// <param name="Reach">How far from the feet the blow goes.</param>
/// <param name="Arc">How wide it is, in degrees.</param>
public record Weapon(int Damage, float Push, float Reach, float Arc);
