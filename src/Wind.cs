using System;
using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>Breeze over the world: everything sways gently, and gusts travel across it in waves.</summary>
public class Wind
{
    private const float SwayPeriod = 2.6f;
    private const float SwayWavelength = 150f;
    private const float CalmStrength = 0.3f;

    private const float GustSize = 130f;
    private const float GustSpeed = 55f;
    private const int GustSeed = 100;

    private static readonly Vector2 Direction = Vector2.Normalize(new Vector2(1f, 0.35f));

    private float _time;

    public void Update(float elapsed)
    {
        _time += elapsed;
    }

    /// <summary>How far a plant at the given point leans, from -1 (left) to 1 (right).</summary>
    public float GetLean(Vector2 position)
    {
        var phase = _time / SwayPeriod - Vector2.Dot(position, Direction) / SwayWavelength;
        var sway = MathF.Sin(phase * MathHelper.TwoPi);
        var gust = Noise.Smooth(position - Direction * GustSpeed * _time, GustSize, GustSeed);

        // A gust makes the sway wider and pushes along the wind.
        return MathHelper.Lerp(CalmStrength, 1f, gust) * MathHelper.Lerp(sway, 1f, gust * 0.4f);
    }
}
