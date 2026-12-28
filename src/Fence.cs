using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Settler.Items;

namespace Settler;

/// <summary>One tile of a fence made of stakes. It joins the pieces around it into corners and crossings.</summary>
public class Fence : Barrier
{
    // The sheet has different stakes with rails, then the same number without them.
    private const int VariantCount = 4;
    private const int StakeSeed = 200;

    // Distance from the middle of the tile to the stakes on its sides.
    private const float StakeOffset = TileGrid.TileSize / 4f;

    private static readonly Vector2 StakeOrigin = new(4, 48);

    private readonly Texture2D _stakes;

    // Whether the stakes go along the screen.
    private bool _isAlongScreen;
    private bool _isJoined;

    public Fence(Item item, Rectangle area, bool isTurned, ContentManager content) : base(item, area, isTurned)
    {
        _stakes = content.Load<Texture2D>(Kind.Sheet);
        _isAlongScreen = isTurned;
    }

    public override Sides Joints => Sides.All;

    protected override IEnumerable<Wall> Walls
    {
        get
        {
            var arms = Arms;

            if ((arms & Sides.Horizontal) != 0)
            {
                yield return CreateWall(
                    new Vector2(arms.HasFlag(Sides.Left) ? Area.Left : Middle.X - HalfThickness, Middle.Y - HalfThickness),
                    new Vector2(arms.HasFlag(Sides.Right) ? Area.Right : Middle.X + HalfThickness, Middle.Y + HalfThickness),
                    Neighbours & Sides.Horizontal);
            }

            if ((arms & Sides.Vertical) != 0)
            {
                yield return CreateWall(
                    new Vector2(Middle.X - HalfThickness, arms.HasFlag(Sides.Up) ? Area.Top : Middle.Y - HalfThickness),
                    new Vector2(Middle.X + HalfThickness, arms.HasFlag(Sides.Down) ? Area.Bottom : Middle.Y + HalfThickness),
                    Neighbours & Sides.Vertical);
            }
        }
    }

    /// <summary>Where the stakes go from the middle of the tile: to the neighbours, and all the way along the fence unless it is a corner.</summary>
    private Sides Arms
    {
        get
        {
            var isCorner = (Neighbours & Along) != 0 && (Neighbours & ~Along) != 0;

            return isCorner ? Neighbours : Neighbours | Along;
        }
    }

    private Sides Along => _isAlongScreen ? Sides.Vertical : Sides.Horizontal;

    public override void Join(Sides neighbours)
    {
        // A lone piece turns to the first one that is placed next to it.
        if (_isJoined && Neighbours == Sides.None && neighbours != Sides.None && (neighbours & Along) == 0)
            _isAlongScreen = !_isAlongScreen;

        _isJoined = true;
        base.Join(neighbours);
    }

    protected override IEnumerable<StructurePart> GetParts()
    {
        var arms = Arms;

        if (arms.HasFlag(Sides.Left))
            yield return CreateStake(new Vector2(-StakeOffset, 0f), hasRails: true);

        if (arms.HasFlag(Sides.Right))
            yield return CreateStake(new Vector2(StakeOffset, 0f), hasRails: true);

        if (arms.HasFlag(Sides.Up))
            yield return CreateStake(new Vector2(0f, -StakeOffset), hasRails: false);

        if (arms.HasFlag(Sides.Down))
            yield return CreateStake(new Vector2(0f, StakeOffset), hasRails: false);

        // One more stake covers the place where the walls meet.
        if ((arms & Sides.Horizontal) != 0 && (arms & Sides.Vertical) != 0)
            yield return CreateStake(new Vector2(0f, 1f), hasRails: false);
    }

    private StructurePart CreateStake(Vector2 offset, bool hasRails)
    {
        var position = Middle + offset;
        var variant = (int)(Noise.At((int)position.X, (int)position.Y, StakeSeed) * VariantCount);

        return CreatePart(_stakes, VariantCount * 2, hasRails ? variant : variant + VariantCount, position, StakeOrigin);
    }
}
