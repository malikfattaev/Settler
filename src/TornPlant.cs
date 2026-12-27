using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>A plant that was just torn out of the ground: flies off head over heels, drops and fades away.</summary>
/// <param name="way">Where it flies along the ground, one pixel long.</param>
/// <param name="side">-1 to turn to the left, 1 to the right.</param>
public class TornPlant(Prop plant, Vector2 way, int side)
{
    // In pixels per second, and per second for gravity.
    private const float Speed = 62f;
    private const float Lift = 135f;
    private const float Gravity = 560f;

    // In radians per second.
    private const float TurnSpeed = 3.6f;

    private const float FadeDuration = 0.16f;

    // The plant turns around the middle of its leaves. A share of its height.
    private const float MiddleHeight = 0.35f;

    private float _height;
    private float _rise = Lift;
    private float _angle;
    private float _lyingTime;
    private bool _hasLanded;

    public Prop Plant => plant;

    /// <summary>Point of the ground under the plant.</summary>
    public Vector2 Ground { get; private set; } = plant.Root;

    public bool IsGone => _lyingTime >= FadeDuration;

    private float Opacity => MathHelper.Clamp(1f - _lyingTime / FadeDuration, 0f, 1f);

    /// <returns>True at the moment the plant drops to the ground.</returns>
    public bool Update(float elapsed)
    {
        if (_hasLanded)
        {
            _lyingTime += elapsed;
            return false;
        }

        _rise -= Gravity * elapsed;
        _height = MathF.Max(0f, _height + _rise * elapsed);
        _angle += TurnSpeed * side * elapsed;
        Ground += way * Speed * elapsed;
        _hasLanded = _height == 0f;

        return _hasLanded;
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle visibleArea)
    {
        Draw(spriteBatch, Ground, Color.White * Opacity, DepthOrder.At(Ground + new Vector2(0f, plant.Kind.Footprint.Y), visibleArea));
    }

    public void DrawShadow(SpriteBatch spriteBatch, Shadows shadows)
    {
        Draw(spriteBatch, shadows.GetSource(Ground), Color.Black * Opacity, 0f);
    }

    private void Draw(SpriteBatch spriteBatch, Vector2 ground, Color color, float layerDepth)
    {
        var (sin, cos) = MathF.SinCos(_angle);
        var toMiddle = plant.Kind.Height * MiddleHeight;
        var root = ground + new Vector2(-sin, cos - 1f) * toMiddle - new Vector2(0f, _height);

        plant.Kind.Draw(spriteBatch, root, plant.Variant, 0f, _angle, color, layerDepth);
    }
}
