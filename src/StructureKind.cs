using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>A kind of thing that the hero places on tiles.</summary>
/// <param name="Sheet">Its picture, or the beginning of the names of its pictures.</param>
/// <param name="Size">In tiles.</param>
/// <param name="Footprint">Half size of the part that touches the ground.</param>
/// <param name="Material">Decides which tool takes the thing apart.</param>
/// <param name="Toughness">How many blows it takes.</param>
/// <param name="CanTurn">Whether it can stand along the screen as well as across.</param>
/// <param name="Fire">Nothing if the thing does not burn.</param>
public record StructureKind(StructureUse Use, string Sheet, Point Size, Vector2 Footprint, Material Material, int Toughness, bool CanTurn = false, Fire Fire = null)
{
    public static readonly StructureKind Campfire = new(
        StructureUse.Fireplace,
        "Nature/Campfire",
        new Point(2, 2),
        new Vector2(16, 11),
        Material.Wood,
        3,
        Fire: new Fire("Nature/CampfireFlame", 32, new Vector2(0, 1), 230f, new Vector3(1.12f, 0.62f, 0.30f), 5f));

    public static readonly StructureKind LogSeat = new(StructureUse.Seat, "Building/Seat", new Point(2, 1), new Vector2(15, 5), Material.Wood, 2, CanTurn: true);

    public static readonly StructureKind WoodenFence = new(StructureUse.Fence, "Building/Stake", new Point(1, 1), new Vector2(8, 4), Material.Wood, 2, CanTurn: true);

    public static readonly StructureKind WoodenGate = new(StructureUse.Gate, "Building/Gate", new Point(4, 1), new Vector2(32, 4), Material.Wood, 3, CanTurn: true);

    /// <summary>Size in tiles of a thing that stands across the screen or is turned along it.</summary>
    public Point GetSize(bool isTurned)
    {
        return isTurned ? new Point(Size.Y, Size.X) : Size;
    }
}
