using System;

namespace Settler;

/// <summary>An offset pulled towards a target that overshoots and swings before it settles.</summary>
public class Spring
{
    private const float Stiffness = 170f;
    private const float Damping = 7f;

    // Longer steps would make the swing grow instead of fade.
    private const float MaxStep = 1f / 30f;

    private const float RestThreshold = 0.02f;

    private float _velocity;

    public float Value { get; private set; }

    public bool IsAtRest => MathF.Abs(Value) < RestThreshold && MathF.Abs(_velocity) < RestThreshold;

    /// <summary>Adds to the speed at once, like a blow.</summary>
    public void Push(float speed)
    {
        _velocity += speed;
    }

    public void Update(float target, float elapsed)
    {
        var step = MathF.Min(elapsed, MaxStep);

        _velocity += ((target - Value) * Stiffness - _velocity * Damping) * step;
        Value += _velocity * step;
    }
}
