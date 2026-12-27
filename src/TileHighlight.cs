using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>Frame around the tile under the pointer: yellow if something can be placed there, red if not.</summary>
public class TileHighlight
{
    // How far from the hero's feet a tile can be to place something on it.
    private const float Reach = 88f;

    private const float FillOpacity = 0.36f;
    private const float FrameOpacity = 0.95f;

    // How fast the frame catches up with the pointer, changes colour and appears.
    private const float FollowSpeed = 32f;
    private const float ColorSpeed = 20f;
    private const float FadeSpeed = 14f;

    private static readonly Color FreeColor = new(255, 224, 92);
    private static readonly Color BlockedColor = new(236, 88, 80);

    private readonly Texture2D _pixel;

    private Vector2 _corner;
    private float _blockedShare;
    private float _opacity;

    public TileHighlight(GraphicsDevice graphicsDevice)
    {
        _pixel = new Texture2D(graphicsDevice, 1, 1);
        _pixel.SetData([Color.White]);
    }

    /// <param name="pointer">Point of the world under the pointer, or nothing if the frame should be hidden.</param>
    public void Update(float elapsed, Vector2? pointer, Hero hero, Forest forest)
    {
        _opacity = Approach(_opacity, pointer is null ? 0f : 1f, FadeSpeed * elapsed);

        if (pointer is not { } position)
            return;

        var area = TileGrid.GetArea(TileGrid.GetTile(position));
        var isFree = CanPlaceOn(area, hero, forest);
        var isAppearing = _opacity < 0.1f;

        // A hidden frame appears right in its place instead of flying in from the last one.
        _corner = isAppearing ? area.Location.ToVector2() : Vector2.Lerp(area.Location.ToVector2(), _corner, MathF.Exp(-FollowSpeed * elapsed));
        _blockedShare = isAppearing ? (isFree ? 0f : 1f) : Approach(_blockedShare, isFree ? 0f : 1f, ColorSpeed * elapsed);
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        const int size = TileGrid.TileSize;
        var color = Color.Lerp(FreeColor, BlockedColor, _blockedShare) * _opacity;

        DrawPart(new Rectangle(1, 1, size - 2, size - 2), color * FillOpacity);

        // The corners stay open, which makes the frame look rounded.
        DrawPart(new Rectangle(1, 0, size - 2, 1), color * FrameOpacity);
        DrawPart(new Rectangle(1, size - 1, size - 2, 1), color * FrameOpacity);
        DrawPart(new Rectangle(0, 1, 1, size - 2), color * FrameOpacity);
        DrawPart(new Rectangle(size - 1, 1, 1, size - 2), color * FrameOpacity);

        void DrawPart(Rectangle part, Color partColor)
        {
            spriteBatch.Draw(_pixel, _corner + part.Location.ToVector2(), null, partColor, 0f, Vector2.Zero, part.Size.ToVector2(), SpriteEffects.None, 0f);
        }
    }

    private static bool CanPlaceOn(Rectangle area, Hero hero, Forest forest)
    {
        var isNear = Vector2.Distance(area.Center.ToVector2(), hero.Feet) <= Reach;

        return isNear && !hero.StandsOn(area) && !forest.Occupies(area);
    }

    private static float Approach(float current, float target, float maxChange)
    {
        return current + Math.Clamp(target - current, -maxChange, maxChange);
    }
}
