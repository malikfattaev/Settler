using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Settler.Items;

namespace Settler;

/// <summary>A thing that the hero has placed on the ground.</summary>
/// <param name="item">What it was before and turns into when it is taken apart.</param>
/// <param name="area">Tiles it stands on.</param>
/// <param name="sheet">Its picture. Things that can burn have a second one next to it, with embers.</param>
/// <param name="flames">Nothing if it can't burn.</param>
public class Structure(Item item, Rectangle area, Texture2D sheet, Flames flames)
{
    // A placed thing drops from this height.
    private const float DropHeight = 9f;
    private const float DropDuration = 0.12f;

    // How much brighter a highlighted thing gets, and how fast, in shares per second.
    private const float HighlightStrength = 0.22f;
    private const float HighlightSpeed = 9f;

    // How a blow jolts it from side to side.
    private const float JoltPush = 200f;

    private readonly Spring _jolt = Spring.CreateJolt();
    private readonly Point _size = new(flames is null ? sheet.Width : sheet.Width / 2, sheet.Height);

    private float _age;
    private float _highlight;

    public Item Item => item;

    public StructureKind Kind => item.Places;

    public Flames Flames => flames;

    public Rectangle Area => area;

    public Vector2 Middle => area.Center.ToVector2();

    public Oval Base => new(Middle, Kind.Footprint);

    /// <summary>Point nearest to the viewer.</summary>
    public Vector2 Front => Middle + new Vector2(0f, Kind.Footprint.Y);

    /// <summary>Blows taken so far.</summary>
    public int Damage { get; set; }

    public bool IsHighlighted { get; set; }

    /// <summary>Whether the picture of the thing or its fire takes the point.</summary>
    public bool Contains(Vector2 point)
    {
        return new Rectangle((Middle - Kind.Origin).ToPoint(), _size).Contains(point) || flames is not null && flames.Contains(point);
    }

    /// <param name="side">-1 to push it to the left, 1 to the right.</param>
    public void Shake(int side)
    {
        _jolt.Push(JoltPush * side);
    }

    public void Update(float elapsed)
    {
        _age += elapsed;
        _jolt.Update(0f, elapsed);
        _highlight = MathHelper.Clamp(_highlight + (IsHighlighted ? HighlightSpeed : -HighlightSpeed) * elapsed, 0f, 1f);
        flames?.Update(elapsed);
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle visibleArea)
    {
        DrawPicture(spriteBatch, 0, Middle, Color.White, DepthOrder.At(Front, visibleArea));

        // A colour without opacity is added to the picture instead of covering it.
        DrawPicture(spriteBatch, 0, Middle, new Color(Color.White * (HighlightStrength * _highlight), 0), DepthOrder.At(Front + Vector2.UnitY * 1.5f, visibleArea));

        if (flames is null)
            return;

        // The next lines on the ground, to stay in front of the thing itself.
        DrawPicture(spriteBatch, 1, Middle, Color.White * MathF.Min(1f, flames.Heat), DepthOrder.At(Front + Vector2.UnitY, visibleArea));
        flames.Draw(spriteBatch, new Vector2(_jolt.Value, 0f), DepthOrder.At(Front + Vector2.UnitY * 2f, visibleArea));
    }

    public void DrawShadow(SpriteBatch spriteBatch, Shadows shadows)
    {
        DrawPicture(spriteBatch, 0, shadows.GetSource(Middle), Color.Black, 0f);
    }

    private void DrawPicture(SpriteBatch spriteBatch, int column, Vector2 position, Color color, float layerDepth)
    {
        var height = DropHeight * MathHelper.Clamp(1f - _age / DropDuration, 0f, 1f);
        var source = new Rectangle(new Point(column, 0) * _size, _size);

        spriteBatch.Draw(sheet, position + new Vector2(_jolt.Value, -height), source, color, 0f, Kind.Origin, 1f, SpriteEffects.None, layerDepth);
    }
}
