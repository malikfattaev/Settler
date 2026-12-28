using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Settler.Items;

namespace Settler;

/// <summary>A thing that the hero has placed on the ground.</summary>
/// <param name="item">What it was before and turns into when it is taken apart.</param>
/// <param name="area">Tiles it stands on.</param>
/// <param name="isTurned">Whether it stands along the screen and not across.</param>
public abstract class Structure(Item item, Rectangle area, bool isTurned)
{
    // A placed thing drops from this height.
    private const float DropHeight = 9f;
    private const float DropDuration = 0.12f;

    // How much brighter a highlighted thing gets, and how fast, in shares per second.
    private const float HighlightStrength = 0.22f;
    private const float HighlightSpeed = 9f;

    // Lines on the ground between a picture and the light over it.
    private const float HighlightLift = 1.5f;

    // How a blow jolts it from side to side.
    private const float JoltPush = 200f;

    private readonly Spring _jolt = Spring.CreateJolt();

    private float _age;
    private float _highlight;

    public Item Item => item;

    public StructureKind Kind => item.Places;

    public Rectangle Area => area;

    public bool IsTurned => isTurned;

    public Vector2 Middle => area.Center.ToVector2();

    /// <summary>Half size of the part that touches the ground.</summary>
    public Vector2 Footprint => isTurned ? new Vector2(Kind.Footprint.Y, Kind.Footprint.X) : Kind.Footprint;

    public Oval Base => new(Middle, Footprint);

    /// <summary>Point nearest to the viewer.</summary>
    public Vector2 Front => Middle + new Vector2(0f, Footprint.Y);

    /// <summary>Blows taken so far.</summary>
    public int Damage { get; set; }

    public bool IsHighlighted { get; set; }

    /// <summary>From how far the hero can use the thing with bare hands. Zero if there is nothing to do with it.</summary>
    public virtual float TouchReach => 0f;

    /// <summary>What the hands do to use the thing. Nothing if they are not needed.</summary>
    public virtual Motion TouchMotion => Motion.Gather;

    /// <summary>Sides where a fence next to it is joined to it.</summary>
    public virtual Sides Joints => Sides.None;

    /// <summary>How far the thing is out of its place.</summary>
    protected Vector2 Offset => new(_jolt.Value, -DropHeight * MathHelper.Clamp(1f - _age / DropDuration, 0f, 1f));

    /// <summary>The hero uses the thing.</summary>
    public virtual void Touch(Hero hero, Structures structures)
    {
    }

    /// <summary>Whether the picture of the thing takes the point.</summary>
    public virtual bool Contains(Vector2 point)
    {
        return GetParts().Any(part => part.Contains(point));
    }

    /// <summary>Whether a click on the point is meant for the thing.</summary>
    public virtual bool IsTouchedAt(Vector2 point)
    {
        return Contains(point);
    }

    /// <summary>Moves a body out of the thing.</summary>
    /// <returns>False if the body was already outside.</returns>
    public virtual bool PushOut(ref Vector2 position, ref Vector2 velocity, Vector2 bodyRadii)
    {
        return Base.PushOut(ref position, ref velocity, bodyRadii);
    }

    /// <summary>Whether nobody can reach from one point to the other because of the thing.</summary>
    public virtual bool Separates(Vector2 from, Vector2 to)
    {
        return false;
    }

    /// <param name="side">-1 to push it to the left, 1 to the right.</param>
    public void Shake(int side)
    {
        _jolt.Push(JoltPush * side);
    }

    public virtual void Update(float elapsed)
    {
        _age += elapsed;
        _jolt.Update(0f, elapsed);
        _highlight = MathHelper.Clamp(_highlight + (IsHighlighted ? HighlightSpeed : -HighlightSpeed) * elapsed, 0f, 1f);
    }

    public virtual void Draw(SpriteBatch spriteBatch, Rectangle visibleArea)
    {
        DrawParts(spriteBatch, visibleArea, Offset, Color.White);

        // A colour without opacity is added to the picture instead of covering it.
        if (_highlight > 0f)
            DrawParts(spriteBatch, visibleArea, Offset, new Color(Color.White * (HighlightStrength * _highlight), 0), HighlightLift);
    }

    /// <summary>Draws the thing as if it was already placed.</summary>
    public void DrawPlan(SpriteBatch spriteBatch, Rectangle visibleArea)
    {
        DrawParts(spriteBatch, visibleArea, Vector2.Zero, Color.White);
    }

    public void DrawShadow(SpriteBatch spriteBatch, Shadows shadows)
    {
        foreach (var part in GetParts())
            DrawPart(spriteBatch, part, shadows.GetSource(part.Position) + Offset, Color.Black, 0f);
    }

    protected abstract IEnumerable<StructurePart> GetParts();

    private void DrawParts(SpriteBatch spriteBatch, Rectangle visibleArea, Vector2 offset, Color color, float lift = 0f)
    {
        foreach (var part in GetParts())
            DrawPart(spriteBatch, part, part.Position + offset, color * part.Opacity, DepthOrder.At(new Vector2(part.Position.X, part.Front + lift), visibleArea));
    }

    private static void DrawPart(SpriteBatch spriteBatch, StructurePart part, Vector2 position, Color color, float layerDepth)
    {
        spriteBatch.Draw(part.Texture, position, part.Source, color, 0f, part.Origin, 1f, SpriteEffects.None, layerDepth);
    }
}
