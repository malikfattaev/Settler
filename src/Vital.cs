using System;

namespace Settler;

/// <summary>Something the hero lives on, such as health.</summary>
public class Vital(int max)
{
    private float _exactValue = max;

    public int Max { get; } = max;

    /// <summary>Rounded up, so it is zero only when nothing is left.</summary>
    public int Value => (int)MathF.Ceiling(_exactValue);

    public float Share => _exactValue / Max;

    public void Change(float amount)
    {
        _exactValue = Math.Clamp(_exactValue + amount, 0f, Max);
    }
}
