using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>Frame around the tiles under the pointer: yellow if the item in the hands can be used there, red if not.</summary>
public class TileHighlight
{
    private const float FillOpacity = 0.36f;
    private const float FrameOpacity = 0.95f;

    // How fast the frame catches up with the pointer, changes colour and appears.
    private const float FollowSpeed = 80f;
    private const float ColorSpeed = 30f;
    private const float FadeSpeed = 14f;

    private static readonly Color FreeColor = new(255, 224, 92);
    private static readonly Color BlockedColor = new(236, 88, 80);

    private readonly Texture2D _pixel;

    private Vector2 _corner;
    private Vector2 _size;
    private float _blockedShare;
    private float _opacity;

    public TileHighlight(GraphicsDevice graphicsDevice)
    {
        _pixel = new Texture2D(graphicsDevice, 1, 1);
        _pixel.SetData([Color.White]);
    }

    /// <param name="target">What to frame, or nothing if the frame should be hidden.</param>
    public void Update(float elapsed, TileTarget? target)
    {
        _opacity = Approach(_opacity, target is null ? 0f : 1f, FadeSpeed * elapsed);

        if (target is not { } tiles)
            return;

        var corner = tiles.Area.Location.ToVector2();
        var size = tiles.Area.Size.ToVector2();
        var targetBlockedShare = tiles.IsPossible ? 0f : 1f;
        var isAppearing = _opacity < 0.1f;

        // A hidden frame appears right in its place instead of flying in from the last one.
        _corner = isAppearing ? corner : Vector2.Lerp(corner, _corner, MathF.Exp(-FollowSpeed * elapsed));
        _size = isAppearing ? size : Vector2.Lerp(size, _size, MathF.Exp(-FollowSpeed * elapsed));
        _blockedShare = isAppearing ? targetBlockedShare : Approach(_blockedShare, targetBlockedShare, ColorSpeed * elapsed);
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        var (width, height) = Vector2.Round(_size).ToPoint();
        var color = Color.Lerp(FreeColor, BlockedColor, _blockedShare) * _opacity;

        DrawPart(new Rectangle(1, 1, width - 2, height - 2), color * FillOpacity);

        // The corners stay open, which makes the frame look rounded.
        DrawPart(new Rectangle(1, 0, width - 2, 1), color * FrameOpacity);
        DrawPart(new Rectangle(1, height - 1, width - 2, 1), color * FrameOpacity);
        DrawPart(new Rectangle(0, 1, 1, height - 2), color * FrameOpacity);
        DrawPart(new Rectangle(width - 1, 1, 1, height - 2), color * FrameOpacity);

        void DrawPart(Rectangle part, Color partColor)
        {
            spriteBatch.Draw(_pixel, _corner + part.Location.ToVector2(), null, partColor, 0f, Vector2.Zero, part.Size.ToVector2(), SpriteEffects.None, 0f);
        }
    }

    private static float Approach(float current, float target, float maxChange)
    {
        return current + Math.Clamp(target - current, -maxChange, maxChange);
    }
}
