using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Settler.Items;

namespace Settler;

/// <summary>Everything the hero has placed in the world.</summary>
public class Structures(ContentManager content, Particles particles)
{
    private const int DustCount = 14;

    // How far the picture and the shadow of a thing reach from its tiles.
    private const int DrawMargin = 60;

    private static readonly (Sides Side, Sides Opposite, Vector2 Way)[] Ways =
    [
        (Sides.Left, Sides.Right, -Vector2.UnitX),
        (Sides.Right, Sides.Left, Vector2.UnitX),
        (Sides.Up, Sides.Down, -Vector2.UnitY),
        (Sides.Down, Sides.Up, Vector2.UnitY)
    ];

    private readonly List<Structure> _structures = [];

    public IEnumerable<Light> Lights => _structures.OfType<Fireplace>().Where(fireplace => fireplace.IsWarm).Select(fireplace => fireplace.Light);

    /// <summary>The thing as it would stand on the tiles, without placing it.</summary>
    public Structure Plan(Item item, Rectangle area, bool isTurned)
    {
        var structure = Create(item, area, isTurned);

        Join(structure);

        return structure;
    }

    /// <param name="area">Free tiles, as many as the thing takes.</param>
    /// <param name="isTurned">Whether it stands along the screen and not across.</param>
    public void Place(Item item, Rectangle area, bool isTurned)
    {
        var structure = Create(item, area, isTurned);

        Join(structure);
        _structures.Add(structure);
        JoinAll();
        particles.Scatter(ParticleStyle.Chip, Farmland.Clods, DustCount, structure.Front, 1f, new Vector2(structure.Footprint.X, 1f));
    }

    public void Remove(Structure structure)
    {
        _structures.Remove(structure);
        JoinAll();
    }

    public bool Occupies(Rectangle area)
    {
        return _structures.Any(structure => structure.Area.Intersects(area));
    }

    /// <summary>Whether a thing around the point has to be turned to continue the fence next to it.</summary>
    /// <returns>Nothing if there is no fence around, or it goes both ways.</returns>
    public bool? SuggestTurn(StructureKind kind, Vector2 point)
    {
        if (kind.Use is not (StructureUse.Fence or StructureUse.Gate))
            return null;

        var isAcross = (FindNeighbours(TileGrid.GetBlock(point, kind.GetSize(isTurned: false))) & Sides.Horizontal) != 0;
        var isAlong = (FindNeighbours(TileGrid.GetBlock(point, kind.GetSize(isTurned: true))) & Sides.Vertical) != 0;

        return isAcross == isAlong ? null : isAlong;
    }

    /// <summary>Moves a body out of the things.</summary>
    /// <returns>False if the body was already outside.</returns>
    public bool PushOut(ref Vector2 position, ref Vector2 velocity, Vector2 bodyRadii)
    {
        var isTouched = false;

        foreach (var structure in _structures)
            isTouched |= structure.PushOut(ref position, ref velocity, bodyRadii);

        return isTouched;
    }

    /// <summary>Whether a fence stands between the points, so nobody can reach from one to the other.</summary>
    public bool Separate(Vector2 from, Vector2 to)
    {
        return _structures.Any(structure => structure.Separates(from, to));
    }

    /// <summary>The thing under the aim, if a blow can reach it.</summary>
    public Structure Find(Hero hero, Vector2 aim, float reach)
    {
        return FindClosest(aim, structure => Aiming.GetGap(structure.Base, hero.Feet) <= reach && structure.Contains(aim));
    }

    /// <summary>The thing under the given point of the world that the hero can use with bare hands from here.</summary>
    public Structure FindTouchable(Hero hero, Vector2 point)
    {
        return FindClosest(point, structure => Aiming.GetGap(structure.Base, hero.Feet) <= structure.TouchReach && structure.TouchReach > 0f && structure.IsTouchedAt(point));
    }

    public Structure FindNearestFireplace(Vector2 point)
    {
        return FindClosest(point, structure => structure is Fireplace);
    }

    /// <summary>Makes one thing a bit brighter than the rest.</summary>
    /// <param name="target">Nothing to leave them all as they are.</param>
    public void Highlight(Structure target)
    {
        foreach (var structure in _structures)
            structure.IsHighlighted = structure == target;
    }

    public void Update(float elapsed)
    {
        foreach (var structure in _structures)
            structure.Update(elapsed);
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle visibleArea)
    {
        foreach (var structure in FindVisible(visibleArea))
            structure.Draw(spriteBatch, visibleArea);
    }

    public void DrawShadows(SpriteBatch spriteBatch, Rectangle visibleArea, Shadows shadows)
    {
        foreach (var structure in FindVisible(visibleArea))
            structure.DrawShadow(spriteBatch, shadows);
    }

    private Structure Create(Item item, Rectangle area, bool isTurned)
    {
        return item.Places.Use switch
        {
            StructureUse.Fireplace => new Fireplace(item, area, content, particles),
            StructureUse.Seat => new LogSeat(item, area, isTurned, content),
            StructureUse.Fence => new Fence(item, area, isTurned, content),
            StructureUse.Gate => new Gate(item, area, isTurned, content),
            _ => throw new ArgumentOutOfRangeException(nameof(item), item.Places.Use, "Nothing is built for this use.")
        };
    }

    private IEnumerable<Structure> FindVisible(Rectangle visibleArea)
    {
        visibleArea.Inflate(DrawMargin, DrawMargin);

        return _structures.Where(structure => structure.Area.Intersects(visibleArea));
    }

    private Structure FindClosest(Vector2 point, Func<Structure, bool> isSuitable)
    {
        return _structures.Where(isSuitable).MinBy(structure => Vector2.Distance(structure.Middle, point));
    }

    private void JoinAll()
    {
        foreach (var structure in _structures)
            Join(structure);
    }

    private void Join(Structure structure)
    {
        if (structure is Barrier barrier)
            barrier.Join(FindNeighbours(barrier.Area));
    }

    /// <summary>Sides of the area where a fence comes to its middle line.</summary>
    private Sides FindNeighbours(Rectangle area)
    {
        var neighbours = Sides.None;

        foreach (var (side, opposite, way) in Ways)
        {
            var nextTile = area.Center.ToVector2() + way * (area.Size.ToVector2() + new Vector2(TileGrid.TileSize)) / 2f;

            if (_structures.Any(structure => structure.Joints.HasFlag(opposite) && structure.Area.Contains(nextTile)))
                neighbours |= side;
        }

        return neighbours;
    }
}
