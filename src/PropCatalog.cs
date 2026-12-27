using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Settler.Items;

namespace Settler;

/// <summary>Everything that grows and lies in the forest.</summary>
public class PropCatalog
{
    private static readonly Color[] BarkChips = [new(247, 228, 191), new(255, 244, 218), new(228, 190, 144)];
    private static readonly Color[] BirchChips = [new(247, 228, 191), new(255, 252, 244), new(228, 190, 144)];
    private static readonly Color[] StoneChips = [new(250, 248, 242), new(156, 159, 176), new(111, 113, 134)];

    private static readonly Color[] PineLeaves = [new(74, 128, 123), new(90, 148, 134), new(172, 212, 178)];
    private static readonly Color[] OakLeaves = [new(82, 140, 112), new(126, 181, 129), new(216, 238, 171)];
    private static readonly Color[] BirchLeaves = [new(108, 159, 112), new(159, 201, 133), new(229, 242, 189)];

    private static readonly Color[] BushLeaves = [new(91, 147, 112), new(138, 189, 131), new(223, 240, 178)];

    public PropCatalog(ContentManager content)
    {
        Trees =
        [
            CreateTree("Pine", 112, new Vector2(9, 5), new Rectangle(12, 30, 88, 176), 5, 7, 4, BarkChips, PineLeaves),
            CreateTree("Oak", 136, new Vector2(11, 5), new Rectangle(18, 14, 100, 120), 5, 7, 4, BarkChips, OakLeaves),
            CreateTree("Birch", 104, new Vector2(7, 4), new Rectangle(16, 12, 72, 134), 4, 5, 3, BirchChips, BirchLeaves)
        ];

        var bush = CreateBush("Bush");
        var berryBush = CreateBush("BerryBush", bush, new ItemStack(ItemCatalog.Berries, 3));
        var rock = new PropKind(Load("Rock"), 60, new Vector2(18, 7))
        {
            Material = Material.Stone,
            Toughness = 4,
            Yield = [new ItemStack(ItemCatalog.Stone, 8)],
            Chips = StoneChips
        };
        var stump = new PropKind(Load("Stump"), 44, new Vector2(11, 6))
        {
            Toughness = 3,
            Yield = [new ItemStack(ItemCatalog.Log, 2)],
            Chips = BarkChips
        };

        LowProps = [bush, bush, berryBush, rock, rock, stump];
        Litter =
        [
            new PropKind(Load("Twig"), 24, new Vector2(8, 3)) { IsSolid = false, Pickings = [new ItemStack(ItemCatalog.Stick, 2)] },
            new PropKind(Load("Pebbles"), 24, new Vector2(7, 3)) { IsSolid = false, Pickings = [new ItemStack(ItemCatalog.Stone, 2)] }
        ];

        Texture2D Load(string name) => content.Load<Texture2D>($"Nature/{name}");

        PropKind CreateBush(string name, PropKind picked = null, params ItemStack[] fruit)
        {
            return new PropKind(Load(name), 60, new Vector2(18, 6), maxLean: 8)
            {
                IsSolid = false,
                Material = Material.Plant,
                Toughness = 1,
                Yield = [new ItemStack(ItemCatalog.Fibre, 4), .. fruit],
                Pickings = fruit,
                Picked = picked,
                Chips = Farmland.Clods,
                Leaves = BushLeaves
            };
        }

        PropKind CreateTree(string name, int width, Vector2 footprint, Rectangle crown, int toughness, int logs, int sticks, Color[] chips, Color[] leaves)
        {
            return new PropKind(Load(name), width, footprint, crown)
            {
                Toughness = toughness,
                Yield = [new ItemStack(ItemCatalog.Log, logs), new ItemStack(ItemCatalog.Stick, sticks)],
                Chips = chips,
                Leaves = leaves,
                Remains = new PropKind(Load($"{name}Stump"), 44, footprint)
                {
                    Toughness = 3,
                    Yield = [new ItemStack(ItemCatalog.Log, 2)],
                    Chips = chips
                }
            };
        }
    }

    // The order decides what prevails in which grove. Repeated kinds are more frequent.
    public PropKind[] Trees { get; }

    public PropKind[] LowProps { get; }

    /// <summary>Small things that can be picked up from the ground.</summary>
    public PropKind[] Litter { get; }
}
