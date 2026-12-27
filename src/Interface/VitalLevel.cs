using System;
using Microsoft.Xna.Framework;

namespace Settler.Interface;

/// <summary>Level of a vital as a bar shows it: it flows to the new value instead of jumping.</summary>
public class VitalLevel(Vital vital)
{
    private const float Speed = 10f;

    /// <summary>From 0 to 1.</summary>
    public float Share { get; private set; } = vital.Share;

    public void Update(float elapsed)
    {
        Share = MathHelper.Lerp(vital.Share, Share, MathF.Exp(-Speed * elapsed));
    }
}
