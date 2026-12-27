using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>The fire of a placed thing. It flares up when lit and dies down when put out.</summary>
/// <param name="middle">Middle of the burning thing.</param>
public class Flames(Fire fire, Texture2D sheet, Vector2 middle)
{
    // In seconds.
    private const float IgnitionDuration = 0.7f;
    private const float DyingDuration = 0.35f;
    private const float FrameDuration = 1f / 14f;

    // How much higher than usual the fire gets while it flares up.
    private const float FlareShare = 0.35f;

    // Rows of the sheet below the middle of the lowest row of the flames.
    private const int BottomMargin = 4;

    // How much the light trembles.
    private const float Flicker = 0.05f;

    private float _age;
    private float _burningTime;

    public bool IsBurning { get; private set; }

    /// <summary>How high the flames are: 0 when there is no fire, over 1 while it flares up, then 1.</summary>
    public float Heat { get; private set; }

    public float SparksPerSecond => fire.SparksPerSecond * Heat;

    /// <summary>Light of the fire at night.</summary>
    public Light Light
    {
        get
        {
            // Waves of different length never repeat together, so the light looks alive.
            var tremble = 1f + Flicker * (MathF.Sin(_age * 7.3f) + 0.6f * MathF.Sin(_age * 12.7f + 1f) + 0.4f * MathF.Sin(_age * 21.1f + 2f));

            return new Light(middle, fire.LightReach * MathF.Min(1f, Heat) * (0.75f + 0.25f * tremble), fire.LightColor * (Heat * tremble));
        }
    }

    /// <param name="delay">Seconds before the first flame.</param>
    public void Ignite(float delay = 0f)
    {
        IsBurning = true;
        _burningTime = -delay;
    }

    public void PutOut()
    {
        IsBurning = false;
    }

    public void Update(float elapsed)
    {
        _age += elapsed;
        _burningTime += elapsed;

        var dying = MathF.Max(0f, Heat - elapsed / DyingDuration);

        // A fire lit again before it has died goes on from where it is.
        Heat = IsBurning ? MathF.Max(dying, GetFlare()) : dying;
    }

    /// <summary>Whether the picture of the burning fire takes the point.</summary>
    public bool Contains(Vector2 point)
    {
        var corner = middle + fire.Bottom - new Vector2(fire.FrameWidth / 2, sheet.Height - BottomMargin);

        return IsBurning && new Rectangle(corner.ToPoint(), new Point(fire.FrameWidth, sheet.Height)).Contains(point);
    }

    /// <param name="offset">How far the burning thing is out of its place.</param>
    public void Draw(SpriteBatch spriteBatch, Vector2 offset, float layerDepth)
    {
        if (Heat == 0f)
            return;

        var frame = (int)(_age / FrameDuration) % (sheet.Width / fire.FrameWidth);
        var source = new Rectangle(frame * fire.FrameWidth, 0, fire.FrameWidth, sheet.Height);
        var origin = new Vector2(fire.FrameWidth / 2, sheet.Height - BottomMargin);

        spriteBatch.Draw(sheet, middle + fire.Bottom + offset, source, Color.White, 0f, origin, new Vector2(MathF.Min(1f, Heat), Heat), SpriteEffects.None, layerDepth);
    }

    private float GetFlare()
    {
        var progress = MathHelper.Clamp(_burningTime / IgnitionDuration, 0f, 1f);

        return MathHelper.SmoothStep(0f, 1f, progress) + MathF.Sin(progress * MathHelper.Pi) * FlareShare;
    }
}
