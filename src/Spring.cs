using System;

namespace Settler;

/// <summary>An offset pulled towards a target that overshoots and swings before it settles.</summary>
/// <param name="stiffness">How hard it pulls back. Stiffer springs swing faster.</param>
/// <param name="damping">How quickly the swing fades.</param>
public class Spring(float stiffness = 170f, float damping = 7f)
{
    // Longer steps would make the swing grow instead of fade.
    private const float MaxStep = 1f / 30f;

    private const float RestThreshold = 0.02f;

    // Low things are too short to swing, so they jolt from side to side, fast.
    private const float JoltStiffness = 1800f;
    private const float JoltDamping = 10f;

    private float _velocity;

    public float Value { get; private set; }

    public bool IsAtRest => MathF.Abs(Value) < RestThreshold && MathF.Abs(_velocity) < RestThreshold;

    /// <summary>A spring for things that are hit. It is out by that many pixels.</summary>
    public static Spring CreateJolt()
    {
        return new Spring(JoltStiffness, JoltDamping);
    }

    /// <summary>Adds to the speed at once, like a blow.</summary>
    public void Push(float speed)
    {
        _velocity += speed;
    }

    public void Update(float target, float elapsed)
    {
        var step = MathF.Min(elapsed, MaxStep);

        _velocity += ((target - Value) * stiffness - _velocity * damping) * step;
        Value += _velocity * step;
    }
}
