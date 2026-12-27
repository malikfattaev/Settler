using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>
/// Renders the world above screen resolution and scales it down, so objects glide between screen pixels instead of jumping.
/// </summary>
public class Canvas
{
    // At this ratio a linear sampler averages exactly the canvas pixels that fall into a screen pixel.
    private const int Supersampling = 2;

    private readonly GraphicsDevice _graphicsDevice;
    private RenderTarget2D _target;

    public Canvas(GraphicsDevice graphicsDevice)
    {
        _graphicsDevice = graphicsDevice;
    }

    /// <summary>Converts screen coordinates to canvas coordinates.</summary>
    public Matrix Transform { get; } = Matrix.CreateScale(Supersampling, Supersampling, 1f);

    public void FitToScreen(Point screenSize)
    {
        var size = screenSize * new Point(Supersampling);

        _target?.Dispose();
        _target = new RenderTarget2D(_graphicsDevice, size.X, size.Y);
    }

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
