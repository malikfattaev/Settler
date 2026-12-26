using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>Warm daylight over the world with the soft shade of drifting clouds.</summary>
public class Sunlight
{
    private const float CloudScale = 3f;

    // Shadow length relative to the height of the object, along each axis.
    private const float ShadowLengthX = 0.45f;
    private const float ShadowLengthY = 0.4f;

    // Pixels per second.
    private static readonly Vector2 CloudDrift = new(18f, 7f);

    // Multiplies the picture by the texture at double strength, so it can both darken and brighten.
    private static readonly BlendState Modulate = new()
    {
        ColorSourceBlend = Blend.DestinationColor,
        ColorDestinationBlend = Blend.SourceColor,
        AlphaSourceBlend = Blend.Zero,
        AlphaDestinationBlend = Blend.One
    };

    private readonly Texture2D _clouds;

    private Vector2 _cloudOffset;

    public Sunlight(ContentManager content)
    {
        _clouds = content.Load<Texture2D>("Light/Clouds");
    }

    /// <summary>Lays an upright object standing at the given point down on the ground, away from the sun.</summary>
    public static Matrix CastShadowFrom(Vector2 feet)
    {
        var projection = Matrix.Identity;
        projection.M21 = -ShadowLengthX;
        projection.M22 = -ShadowLengthY;

        return Matrix.CreateTranslation(-feet.X, -feet.Y, 0f) * projection * Matrix.CreateTranslation(feet.X, feet.Y, 0f);
    }

    public void Update(float elapsed)
    {
        _cloudOffset += CloudDrift * elapsed;
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle area, Matrix transform)
    {
        var tileSize = _clouds.Bounds.Size.ToVector2() * CloudScale;
        var start = Vector2.Floor((area.Location.ToVector2() - _cloudOffset) / tileSize) * tileSize + _cloudOffset;

        spriteBatch.Begin(blendState: Modulate, samplerState: SamplerState.LinearWrap, transformMatrix: transform);

        for (var y = start.Y; y < area.Bottom; y += tileSize.Y)
        {
            for (var x = start.X; x < area.Right; x += tileSize.X)
                spriteBatch.Draw(_clouds, new Vector2(x, y), null, Color.White, 0f, Vector2.Zero, CloudScale, SpriteEffects.None, 0f);
        }

        spriteBatch.End();
    }
}
