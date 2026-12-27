using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>A kind of thing that the hero places on tiles.</summary>
/// <param name="Sheet">Name of its picture.</param>
/// <param name="Size">In tiles.</param>
/// <param name="Origin">Point of the picture over the middle of the tiles.</param>
/// <param name="Footprint">Half size of the part that touches the ground.</param>
/// <param name="Material">Decides which tool takes the thing apart.</param>
/// <param name="Toughness">How many blows it takes.</param>
/// <param name="Fire">Nothing if the thing does not burn.</param>
public record StructureKind(string Sheet, Point Size, Vector2 Origin, Vector2 Footprint, Material Material, int Toughness, Fire Fire = null)
{
    public static readonly StructureKind Campfire = new(
        "Campfire",
        new Point(2, 2),
        new Vector2(24, 24),
        new Vector2(16, 11),
        Material.Wood,
        3,
        new Fire("CampfireFlame", 32, new Vector2(0, 1), 230f, new Vector3(1.12f, 0.62f, 0.30f), 5f));
}
