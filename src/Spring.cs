using System;
using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>An offset pulled towards a target that overshoots and swings before it settles.</summary>
public class Spring
{
    private const float Stiffness = 170f;
    private const float Damping = 7f;

    // Longer steps would make the swing grow instead of fade.
    private const float MaxStep = 1f / 30f;

    private const float RestThreshold = 0.02f;

    private Vector2 _velocity;

    public Vector2 Value { get; private set; }

    public bool IsAtRest => Value.Length() < RestThreshold && _velocity.Length() < RestThreshold;

    public void Update(Vector2 target, float elapsed)
    {
        var step = MathF.Min(elapsed, MaxStep);

        _velocity += ((target - Value) * Stiffness - _velocity * Damping) * step;
        Value += _velocity * step;
    }
}
