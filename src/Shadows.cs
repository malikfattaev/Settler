using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>Shade that objects cast on the ground. It is collected into one picture first, so overlapping shadows don't add up.</summary>
public class Shadows
{
    private const float Opacity = 0.2f;

    // Shadow length relative to the height of the object, along each axis.
    private const float LengthX = 0.45f;
    private const float LengthY = 0.4f;

    /// <summary>Clears the shade under everything drawn with it.</summary>
    public static readonly BlendState Erase = new()
    {
        ColorSourceBlend = Blend.Zero,
        ColorDestinationBlend = Blend.InverseSourceAlpha,
        AlphaSourceBlend = Blend.Zero,
        AlphaDestinationBlend = Blend.InverseSourceAlpha
    };

    private readonly GraphicsDevice _graphicsDevice;
    private readonly RenderTarget2D _target;

    public Shadows(GraphicsDevice graphicsDevice)
    {
        var size = graphicsDevice.Viewport.Bounds.Size;

        _graphicsDevice = graphicsDevice;
        _target = new RenderTarget2D(graphicsDevice, size.X, size.Y);
    }

    /// <summary>Lays upright objects down on the ground, away from the sun.</summary>
    public static Matrix Projection { get; } = new(
        1f, 0f, 0f, 0f,
        -LengthX, -LengthY, 0f, 0f,
        0f, 0f, 1f, 0f,
        0f, 0f, 0f, 1f);

    /// <summary>Where to draw an object under <see cref="Projection"/> so that its shadow starts at the given point.</summary>
    public static Vector2 GetSource(Vector2 ground)
    {
        var y = -ground.Y / LengthY;

        return new Vector2(ground.X + y * LengthX, y);
    }

    public void Begin()
    {
        _graphicsDevice.SetRenderTarget(_target);
        _graphicsDevice.Clear(Color.Transparent);
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        spriteBatch.Draw(_target, Vector2.Zero, Color.White * Opacity);
    }
}
