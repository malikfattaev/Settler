using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>
/// Light over the world: the sky with the soft shade of drifting clouds, and fires.
/// It is collected into one picture, then the world is multiplied by it.
/// </summary>
public class Lighting
{
    private const float CloudScale = 3f;

    // Light is soft, so a much smaller picture is enough.
    private const int Downscaling = 4;

    // The ground is seen at an angle, so a round spot of light looks lower than it is wide.
    private const float SpotHeight = 0.8f;

    // The picture keeps half of the light, as the clouds already do. It leaves room for places brighter than daylight.
    private const float Exposure = 0.5f;

    // Pixels per second.
    private static readonly Vector2 CloudDrift = new(18f, 7f);

    // Multiplies the world by the picture at double strength.
    private static readonly BlendState Modulate = new()
    {
        ColorSourceBlend = Blend.DestinationColor,
        ColorDestinationBlend = Blend.SourceColor,
        AlphaSourceBlend = Blend.Zero,
        AlphaDestinationBlend = Blend.One
    };

    private static readonly BlendState Add = new()
    {
        ColorSourceBlend = Blend.One,
        ColorDestinationBlend = Blend.One,
        AlphaSourceBlend = Blend.One,
        AlphaDestinationBlend = Blend.One
    };

    private readonly GraphicsDevice _graphicsDevice;
    private readonly Texture2D _clouds;
    private readonly Texture2D _glow;

    private RenderTarget2D _target;
    private Vector2 _cloudOffset;

    public Lighting(GraphicsDevice graphicsDevice, ContentManager content)
    {
        _graphicsDevice = graphicsDevice;
        _clouds = content.Load<Texture2D>("Light/Clouds");
        _glow = content.Load<Texture2D>("Light/Glow");
    }

    public void FitToScreen(Point screenSize)
    {
        _target?.Dispose();

        // Rounded up, so the picture covers the last pixels of the screen.
        _target = new RenderTarget2D(_graphicsDevice, (screenSize.X + Downscaling - 1) / Downscaling, (screenSize.Y + Downscaling - 1) / Downscaling);
    }

    public void Update(float elapsed)
    {
        _cloudOffset += CloudDrift * elapsed;
    }

    /// <param name="skyLight">Colour of the light from the sky, where one leaves the world as it is.</param>
    /// <param name="transform">Converts the world to the screen.</param>
    public void Collect(SpriteBatch spriteBatch, Rectangle visibleArea, Matrix transform, Vector3 skyLight, IEnumerable<Light> lights)
    {
        var toPicture = transform * Matrix.CreateScale(1f / Downscaling, 1f / Downscaling, 1f);

        _graphicsDevice.SetRenderTarget(_target);

        spriteBatch.Begin(blendState: BlendState.Opaque, samplerState: SamplerState.LinearWrap, transformMatrix: toPicture);
        DrawClouds(spriteBatch, visibleArea, new Color(skyLight));
        spriteBatch.End();

        spriteBatch.Begin(blendState: Add, samplerState: SamplerState.LinearClamp, transformMatrix: toPicture);

        foreach (var light in lights)
            DrawSpot(spriteBatch, light);

        spriteBatch.End();
    }

    /// <summary>Lights everything that is already on the screen.</summary>
    public void Draw(SpriteBatch spriteBatch)
    {
        spriteBatch.Begin(blendState: Modulate, samplerState: SamplerState.LinearClamp);
        spriteBatch.Draw(_target, Vector2.Zero, null, Color.White, 0f, Vector2.Zero, Downscaling, SpriteEffects.None, 0f);
        spriteBatch.End();
    }

    private void DrawClouds(SpriteBatch spriteBatch, Rectangle area, Color tint)
    {
        var tileSize = _clouds.Bounds.Size.ToVector2() * CloudScale;
        var start = Vector2.Floor((area.Location.ToVector2() - _cloudOffset) / tileSize) * tileSize + _cloudOffset;

        for (var y = start.Y; y < area.Bottom; y += tileSize.Y)
        {
            for (var x = start.X; x < area.Right; x += tileSize.X)
                spriteBatch.Draw(_clouds, new Vector2(x, y), null, tint, 0f, Vector2.Zero, CloudScale, SpriteEffects.None, 0f);
        }
    }

    private void DrawSpot(SpriteBatch spriteBatch, Light light)
    {
        var middle = _glow.Bounds.Size.ToVector2() / 2f;
        var scale = new Vector2(1f, SpotHeight) * light.Reach / middle;

        spriteBatch.Draw(_glow, light.Position, null, new Color(light.Color * Exposure), 0f, middle, scale, SpriteEffects.None, 0f);
    }
}
