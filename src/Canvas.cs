using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>
/// Renders the world above screen resolution and scales it down, so objects glide between screen pixels instead of jumping.
/// </summary>
public class Canvas
{
    private const int Supersampling = 2;

    private readonly GraphicsDevice _graphicsDevice;
    private readonly RenderTarget2D _target;

    public Canvas(GraphicsDevice graphicsDevice)
    {
        var size = graphicsDevice.Viewport.Bounds.Size * new Point(Supersampling);

        _graphicsDevice = graphicsDevice;

        // Mipmaps average every block of canvas pixels into a single screen pixel.
        _target = new RenderTarget2D(graphicsDevice, size.X, size.Y, mipMap: true, SurfaceFormat.Color, DepthFormat.None);
    }

    /// <summary>Converts screen coordinates to canvas coordinates.</summary>
    public Matrix Transform { get; } = Matrix.CreateScale(Supersampling, Supersampling, 1f);

    public void Begin()
    {
        _graphicsDevice.SetRenderTarget(_target);
    }

    public void End(SpriteBatch spriteBatch)
    {
        _graphicsDevice.SetRenderTarget(null);

        spriteBatch.Begin(blendState: BlendState.Opaque, samplerState: SamplerState.LinearClamp);
        spriteBatch.Draw(_target, _graphicsDevice.Viewport.Bounds, Color.White);
        spriteBatch.End();
    }
}
