using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Settler.Items;

namespace Settler;

/// <summary>A thing that the hero has placed on the ground.</summary>
/// <param name="item">What it was before and turns into when it is taken apart.</param>
/// <param name="area">Tiles it stands on.</param>
/// <param name="flames">Nothing if it does not burn.</param>
public class Structure(Item item, Rectangle area, Texture2D picture, Texture2D flames)
{
    // A placed thing drops from this height.
    private const float DropHeight = 9f;
    private const float DropDuration = 0.12f;

    // The fire starts a bit later and flares up. In seconds.
    private const float IgnitionDelay = 0.3f;
    private const float IgnitionDuration = 0.7f;
    private const float FlareShare = 0.35f;

    private const float FlameFrameDuration = 1f / 14f;

    // Rows of the flames below the middle of their lowest row.
    private const int FlameMargin = 4;

    // How much the light of the fire trembles.
    private const float Flicker = 0.05f;

    // How a blow jolts it from side to side.
    private const float JoltPush = 200f;

    private readonly Spring _jolt = Spring.CreateJolt();

    private float _age;

    public Item Item => item;

    public StructureKind Kind => item.Places;

    public Rectangle Area => area;

    public Vector2 Middle => area.Center.ToVector2();

    public Oval Base => new(Middle, Kind.Footprint);

    /// <summary>Point nearest to the viewer.</summary>
    public Vector2 Front => Middle + new Vector2(0f, Kind.Footprint.Y);

    /// <summary>Blows taken so far.</summary>
    public int Damage { get; set; }

    /// <summary>How high the flames are: 0 before the fire starts, over 1 while it flares up, then 1.</summary>
    public float Heat
    {
        get
        {
            var progress = MathHelper.Clamp((_age - IgnitionDelay) / IgnitionDuration, 0f, 1f);

            return MathHelper.SmoothStep(0f, 1f, progress) + MathF.Sin(progress * MathHelper.Pi) * FlareShare;
        }
    }

    /// <summary>Light of the fire at night.</summary>
    public Light Light
    {
        get
        {
            // Waves of different length never repeat together, so the light looks alive.
            var tremble = 1f + Flicker * (MathF.Sin(_age * 7.3f) + 0.6f * MathF.Sin(_age * 12.7f + 1f) + 0.4f * MathF.Sin(_age * 21.1f + 2f));
            var strength = Heat * tremble;

            return new Light(Middle, Kind.Fire.LightReach * MathF.Min(1f, Heat) * (0.75f + 0.25f * tremble), Kind.Fire.LightColor * strength);
        }
    }

    /// <summary>Whether the picture of the thing takes the point.</summary>
    public bool Contains(Vector2 point)
    {
        return new Rectangle((Middle - Kind.Origin).ToPoint(), picture.Bounds.Size).Contains(point);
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
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle visibleArea)
    {
        DrawPicture(spriteBatch, Middle, Color.White, DepthOrder.At(Front, visibleArea));

        if (flames is not null)
            DrawFlames(spriteBatch, DepthOrder.At(Front + Vector2.UnitY, visibleArea));
    }

    public void DrawShadow(SpriteBatch spriteBatch, Shadows shadows)
    {
        DrawPicture(spriteBatch, shadows.GetSource(Middle), Color.Black, 0f);
    }

    private void DrawPicture(SpriteBatch spriteBatch, Vector2 position, Color color, float layerDepth)
    {
        var height = DropHeight * MathHelper.Clamp(1f - _age / DropDuration, 0f, 1f);

        spriteBatch.Draw(picture, position + new Vector2(_jolt.Value, -height), null, color, 0f, Kind.Origin, 1f, SpriteEffects.None, layerDepth);
    }

    private void DrawFlames(SpriteBatch spriteBatch, float layerDepth)
    {
        var fire = Kind.Fire;
        var frame = (int)(_age / FlameFrameDuration) % (flames.Width / fire.FrameWidth);
        var source = new Rectangle(frame * fire.FrameWidth, 0, fire.FrameWidth, flames.Height);
        var origin = new Vector2(fire.FrameWidth / 2, flames.Height - FlameMargin);
        var scale = new Vector2(MathF.Min(1f, Heat), Heat);

        spriteBatch.Draw(flames, Middle + fire.Bottom + new Vector2(_jolt.Value, 0f), source, Color.White, 0f, origin, scale, SpriteEffects.None, layerDepth);
    }
}
