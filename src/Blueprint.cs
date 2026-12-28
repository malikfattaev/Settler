using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>A pale picture of the thing in the hands on the tiles where it would stand. Red if it can't stand there.</summary>
public class Blueprint
{
    private const float Opacity = 0.6f;

    // In shares per second.
    private const float FadeSpeed = 12f;
    private const float ColorSpeed = 16f;

    private static readonly Color BlockedColor = new(255, 128, 118);

    // Part of the world around the tiles that the picture shows. Things rise over their tiles.
    private const int MarginBelow = 20;
    private static readonly Point PictureSize = new(128, 160);

    private readonly GraphicsDevice _graphicsDevice;

    // The thing is collected into one picture first, otherwise its parts would be seen through each other.
    private readonly RenderTarget2D _picture;

    private Structure _plan;
    private float _visibility;
    private float _blockedShare;

    public Blueprint(GraphicsDevice graphicsDevice)
    {
        _graphicsDevice = graphicsDevice;
        _picture = new RenderTarget2D(graphicsDevice, PictureSize.X, PictureSize.Y);
    }

    private Rectangle PictureArea => new(new Point(_plan.Area.Center.X - PictureSize.X / 2, _plan.Area.Bottom + MarginBelow - PictureSize.Y), PictureSize);

    /// <param name="plan">What would be placed, or nothing.</param>
    public void Update(float elapsed, Structure plan, bool isPossible)
    {
        // The last plan stays until it fades out.
        _plan = plan ?? _plan;
        _visibility = Math.Clamp(_visibility + (plan is null ? -FadeSpeed : FadeSpeed) * elapsed, 0f, 1f);

        if (plan is not null)
            _blockedShare = Math.Clamp(_blockedShare + (isPossible ? -ColorSpeed : ColorSpeed) * elapsed, 0f, 1f);
    }

    /// <summary>Prepares the picture. Has to be called before anything is drawn to the screen.</summary>
    public void Collect(SpriteBatch spriteBatch)
    {
        if (_visibility == 0f)
            return;

        _graphicsDevice.SetRenderTarget(_picture);
        _graphicsDevice.Clear(Color.Transparent);

        spriteBatch.Begin(
            SpriteSortMode.FrontToBack,
            samplerState: SamplerState.PointClamp,
            transformMatrix: Matrix.CreateTranslation(new Vector3(-PictureArea.Location.ToVector2(), 0f)));
        _plan.DrawPlan(spriteBatch, PictureArea);
        spriteBatch.End();
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle visibleArea)
    {
        if (_visibility == 0f)
            return;

        var color = Color.Lerp(Color.White, BlockedColor, _blockedShare) * (Opacity * _visibility);

        spriteBatch.Draw(_picture, PictureArea.Location.ToVector2(), null, color, 0f, Vector2.Zero, 1f, SpriteEffects.None, DepthOrder.At(_plan.Front, visibleArea));
    }
}
