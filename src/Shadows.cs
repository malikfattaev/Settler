using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>Shade that objects cast on the ground. It is collected into one picture first, so overlapping shadows don't add up.</summary>
public class Shadows
{
    private const float MaxOpacity = 0.2f;

    // Shade is soft, so a smaller picture is enough and saves a lot of drawing.
    private const int Downscaling = 2;

    // How far down the screen a shadow reaches, relative to the height of the object.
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

    private RenderTarget2D _target;

    // How far to the right a shadow reaches, relative to the height of the object.
    private float _lengthX;
    private float _strength;

    public Shadows(GraphicsDevice graphicsDevice)
    {
        _graphicsDevice = graphicsDevice;
    }

    /// <summary>Lays upright objects down on the ground, away from the light.</summary>
    public Matrix Projection => new(
        1f, 0f, 0f, 0f,
        -_lengthX, -LengthY, 0f, 0f,
        0f, 0f, 1f, 0f,
        0f, 0f, 0f, 1f);

    /// <summary>Where to draw an object under <see cref="Projection"/> so that its shadow starts at the given point.</summary>
    public Vector2 GetSource(Vector2 ground)
    {
        var y = -ground.Y / LengthY;

        return new Vector2(ground.X + y * _lengthX, y);
    }

    /// <summary>Converts screen coordinates to coordinates of the collected picture.</summary>
    public Matrix Transform { get; } = Matrix.CreateScale(1f / Downscaling, 1f / Downscaling, 1f);

    public void FitToScreen(Point screenSize)
    {
        _target?.Dispose();
        _target = new RenderTarget2D(_graphicsDevice, screenSize.X / Downscaling, screenSize.Y / Downscaling);
    }

    /// <param name="lean">How far to the right the shadows reach, relative to the height of the object.</param>
    /// <param name="strength">From 0 to 1.</param>
    public void Update(float lean, float strength)
    {
        _lengthX = lean;
        _strength = strength;
    }

    public void Begin()
    {
        _graphicsDevice.SetRenderTarget(_target);
        _graphicsDevice.Clear(Color.Transparent);
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        spriteBatch.Draw(_target, Vector2.Zero, null, Color.White * (MaxOpacity * _strength), 0f, Vector2.Zero, Downscaling, SpriteEffects.None, 0f);
    }
}
