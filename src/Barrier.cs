using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Settler.Items;

namespace Settler;

/// <summary>A part of a fence. Nobody walks or reaches through it.</summary>
public abstract class Barrier(Item item, Rectangle area, bool isTurned) : Structure(item, area, isTurned)
{
    /// <summary>Half of the thickness of the walls.</summary>
    protected const float HalfThickness = 3f;

    // Shoulders are that much wider than the feet, so at the sides walls keep bodies farther away.
    private const float ShoulderReach = 6f;

    // The stakes reach this far towards the viewer. Whoever stands right behind them is covered.
    private const float FrontReach = 4f;

    /// <summary>Sides where the fence goes on.</summary>
    protected Sides Neighbours { get; private set; }

    protected abstract IEnumerable<Wall> Walls { get; }

    /// <summary>Connects the piece with the fence around it.</summary>
    /// <param name="neighbours">Sides where the fence goes on.</param>
    public virtual void Join(Sides neighbours)
    {
        Neighbours = neighbours;
    }

    protected static Wall CreateWall(Vector2 min, Vector2 max, Sides joints)
    {
        var shoulders = new Vector2(ShoulderReach, 0f);

        return new Wall(min - shoulders, max + shoulders, joints);
    }

    /// <param name="column">Which picture of the sheet it is.</param>
    protected static StructurePart CreatePart(Texture2D sheet, int columnCount, int column, Vector2 position, Vector2 origin)
    {
        var size = new Point(sheet.Width / columnCount, sheet.Height);

        return new StructurePart(sheet, new Rectangle(new Point(column, 0) * size, size), position, origin, position.Y + FrontReach);
    }

    public override bool PushOut(ref Vector2 position, ref Vector2 velocity, Vector2 bodyRadii)
    {
        var isTouched = false;

        foreach (var wall in Walls)
            isTouched |= wall.PushOut(ref position, ref velocity, bodyRadii);

        return isTouched;
    }

    public override bool Separates(Vector2 from, Vector2 to)
    {
        return Walls.Any(wall => wall.Crosses(from, to));
    }
}
