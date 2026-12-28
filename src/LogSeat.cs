using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Settler.Items;

namespace Settler;

/// <summary>A log to sit on. There is room for two.</summary>
public class LogSeat : Structure
{
    // How far from the middle of the log those who sit on it are.
    private const float PlaceDistance = 8f;

    // From how far a fire makes the hero turn to it.
    private const float FireDistance = 150f;

    // Where the feet are when the hero sits on the log with the face or the back to the viewer, or sideways.
    private const float FeetInFront = 6f;
    private const float FeetBehind = -2f;
    private const float FeetAside = 3f;

    private static readonly Vector2 Origin = new(18, 14);
    private static readonly Vector2 TurnedOrigin = new(9, 24);

    private readonly Texture2D _sheet;

    public LogSeat(Item item, Rectangle area, bool isTurned, ContentManager content) : base(item, area, isTurned)
    {
        _sheet = content.Load<Texture2D>(isTurned ? $"{Kind.Sheet}Turned" : Kind.Sheet);
    }

    public override float TouchReach => 26f;

    public override Motion TouchMotion => null;

    private Wall Wall => new(Middle - Footprint, Middle + Footprint, Sides.None);

    public override void Touch(Hero hero, Structures structures)
    {
        hero.Sit(FindPlace(hero, structures));
    }

    public override bool PushOut(ref Vector2 position, ref Vector2 velocity, Vector2 bodyRadii)
    {
        return Wall.PushOut(ref position, ref velocity, bodyRadii);
    }

    protected override IEnumerable<StructurePart> GetParts()
    {
        yield return new StructurePart(_sheet, _sheet.Bounds, Middle, IsTurned ? TurnedOrigin : Origin, Front.Y);
    }

    /// <summary>The half of the log closer to the hero, with the face to the fire. Without a fire, to the side the hero came from.</summary>
    private SittingPlace FindPlace(Hero hero, Structures structures)
    {
        var along = IsTurned ? Vector2.UnitY : Vector2.UnitX;
        var place = new[] { Middle - along * PlaceDistance, Middle + along * PlaceDistance }.MinBy(place => Vector2.Distance(place, hero.Feet));

        var fire = structures.FindNearestFireplace(Middle);
        var sight = (fire is not null && Vector2.Distance(fire.Middle, Middle) < FireDistance ? fire.Middle : hero.Feet) - Middle;

        if (IsTurned)
            return sight.X < 0f
                ? new SittingPlace(place - new Vector2(FeetAside, 0f), Direction.Left, Front.Y + 1f)
                : new SittingPlace(place + new Vector2(FeetAside, 0f), Direction.Right, Front.Y + 1f);

        // With the back to the viewer the log hides the legs.
        return sight.Y < 0f
            ? new SittingPlace(place + new Vector2(0f, FeetBehind), Direction.Up, Front.Y - 1f)
            : new SittingPlace(place + new Vector2(0f, FeetInFront), Direction.Down, Front.Y + 1f);
    }
}
