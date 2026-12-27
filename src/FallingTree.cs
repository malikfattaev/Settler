using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>A tree that was just cut: tips over faster and faster, hits the ground, bounces a little and fades away.</summary>
/// <param name="side">-1 to fall to the left, 1 to the right.</param>
public class FallingTree(Prop tree, int side)
{
    // Angles in radians, measured from the upright position.
    private const float StartSpeed = 0.35f;
    private const float Gravity = 6.5f;
    private const float LyingAngle = 1.5f;
    private const float Bounce = 0.16f;

    // In seconds.
    private const float LyingDuration = 0.45f;
    private const float FadeDuration = 0.35f;

    private float _angle;
    private float _speed = StartSpeed;
    private float _lyingTime;

    public Prop Tree => tree;

    public int Side => side;

    public bool HasLanded { get; private set; }

    public bool IsGone => _lyingTime >= LyingDuration + FadeDuration;

    private float Opacity => MathHelper.Clamp((LyingDuration + FadeDuration - _lyingTime) / FadeDuration, 0f, 1f);

    /// <returns>True at the moment the tree hits the ground.</returns>
    public bool Update(float elapsed)
    {
        _speed += Gravity * MathF.Sin(_angle) * elapsed;
        _angle += _speed * elapsed;

        if (HasLanded)
            _lyingTime += elapsed;

        if (_angle < LyingAngle)
            return false;

        var isFirstHit = !HasLanded;

        _angle = LyingAngle;
        _speed = isFirstHit ? -_speed * Bounce : 0f;
        HasLanded = true;

        return isFirstHit;
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle visibleArea)
    {
        tree.Kind.DrawFalling(spriteBatch, tree.Root, tree.Variant, _angle * side, Color.White * Opacity, DepthOrder.At(tree.Front, visibleArea));
    }

    public void DrawShadow(SpriteBatch spriteBatch, Shadows shadows)
    {
        tree.Kind.DrawFalling(spriteBatch, shadows.GetSource(tree.Root), tree.Variant, _angle * side, Color.Black * Opacity, 0f);
    }
}
