using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Settler.Items;

namespace Settler;

/// <summary>A way through a fence. The hero opens and closes its two leaves, zombies can't.</summary>
public class Gate : Barrier
{
    // The sheet has different boards with rails, then the same number without them.
    private const int VariantCount = 2;

    // Boards in a leaf and the distance between their middles.
    private const int BoardCount = 4;
    private const float BoardWidth = 6f;

    // How high over the ground the leaves are.
    private const int LeafHeight = 38;

    // Width of a post at each end.
    private const float PostWidth = 8f;

    private const float OpeningDuration = 0.35f;

    private static readonly Vector2 PostOrigin = new(4, 48);
    private static readonly Vector2 BoardOrigin = new(3, 48);

    private readonly Texture2D _post;
    private readonly Texture2D _boards;

    private bool _isOpen;

    // From 0 when closed to 1 when open.
    private float _openness;

    public Gate(Item item, Rectangle area, bool isTurned, ContentManager content) : base(item, area, isTurned)
    {
        _post = content.Load<Texture2D>($"{Kind.Sheet}Post");
        _boards = content.Load<Texture2D>($"{Kind.Sheet}Board");
    }

    public override float TouchReach => 44f;

    public override Sides Joints => IsTurned ? Sides.Vertical : Sides.Horizontal;

    protected override IEnumerable<Wall> Walls
    {
        get
        {
            var (start, end) = (Middle - Along * HalfLength, Middle + Along * HalfLength);
            var (before, after) = IsTurned ? (Sides.Up, Sides.Down) : (Sides.Left, Sides.Right);

            if (!_isOpen)
            {
                yield return CreateBar(start, end, Neighbours & Joints);
                yield break;
            }

            yield return CreateBar(start, start + Along * PostWidth, Neighbours & before);
            yield return CreateBar(end - Along * PostWidth, end, Neighbours & after);

            // The open leaves.
            var leaf = Outside * BoardWidth * BoardCount;

            yield return CreateBar(start + Along * PostWidth, start + Along * PostWidth + leaf, Sides.None);
            yield return CreateBar(end - Along * PostWidth, end - Along * PostWidth + leaf, Sides.None);
        }
    }

    private float HalfLength => MathF.Max(Area.Width, Area.Height) / 2f;

    /// <summary>The way of the fence.</summary>
    private Vector2 Along => IsTurned ? Vector2.UnitY : Vector2.UnitX;

    /// <summary>Where the leaves open to: away from the viewer or to the right.</summary>
    private Vector2 Outside => IsTurned ? Vector2.UnitX : -Vector2.UnitY;

    public override void Touch(Hero hero, Structures structures)
    {
        _isOpen = !_isOpen;
    }

    /// <summary>The open gate is closed with a click where its leaves were.</summary>
    public override bool IsTouchedAt(Vector2 point)
    {
        return Contains(point) || new Rectangle(Area.X, Area.Y - LeafHeight, Area.Width, Area.Height + LeafHeight).Contains(point);
    }

    public override void Update(float elapsed)
    {
        base.Update(elapsed);

        var change = elapsed / OpeningDuration;

        _openness = MathHelper.Clamp(_openness + (_isOpen ? change : -change), 0f, 1f);
    }

    protected override IEnumerable<StructurePart> GetParts()
    {
        foreach (var side in new[] { -1, 1 })
        {
            var end = Middle + Along * (side * HalfLength);
            var post = end - Along * (side * PostWidth / 2f);

            yield return CreatePart(_post, 1, 0, post, PostOrigin);

            var angle = MathHelper.SmoothStep(0f, MathHelper.PiOver2, _openness);
            var leaf = -Along * side * MathF.Cos(angle) + Outside * MathF.Sin(angle);
            var hinge = end - Along * (side * PostWidth);

            for (var i = 0; i < BoardCount; i++)
                yield return CreateBoard(hinge + leaf * (BoardWidth * (i + 0.5f)), i, isAcross: MathF.Abs(leaf.X) > MathF.Abs(leaf.Y));
        }
    }

    /// <summary>A wall along the line between the points.</summary>
    private static Wall CreateBar(Vector2 start, Vector2 end, Sides joints)
    {
        var thickness = MathF.Abs(end.X - start.X) > MathF.Abs(end.Y - start.Y) ? new Vector2(0f, HalfThickness) : new Vector2(HalfThickness, 0f);

        return CreateWall(Vector2.Min(start, end) - thickness, Vector2.Max(start, end) + thickness, joints);
    }

    /// <param name="isAcross">Whether the leaf is seen from its wide side, where the rails are.</param>
    private StructurePart CreateBoard(Vector2 position, int variant, bool isAcross)
    {
        return CreatePart(_boards, VariantCount * 2, isAcross ? variant % VariantCount : variant % VariantCount + VariantCount, position, BoardOrigin);
    }
}
