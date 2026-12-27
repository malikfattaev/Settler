using System;
using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>What comes from the sky at every hour: light, its colour, and how it casts shadows.</summary>
public static class Sky
{
    // Hours when the sun and the moon come up and go down. The moon goes down on the next day.
    private const float SunUp = 5.5f;
    private const float SunDown = 19.7f;
    private const float MoonUp = 20.2f;
    private const float MoonDown = 29f;

    // How strong the shadows are in the moonlight, compared to the ones in the sun.
    private const float MoonShadow = 0.6f;

    // Shadows are weak while the light is this low, as a share of its highest place.
    private const float LowLight = 0.35f;

    // How far to a side a shadow leans when its light is at the horizon, relative to the height of the object.
    private const float MaxLean = 0.55f;

    // Brightness at which it is dark enough for a fire to give all its light.
    private const float DarkBrightness = 0.45f;

    // Colour that everything is multiplied by. Between the hours it changes smoothly.
    private static readonly (float Hour, Vector3 Light)[] Lights =
    [
        (0f, new(0.34f, 0.40f, 0.66f)),
        (4.2f, new(0.34f, 0.40f, 0.66f)),
        (5.5f, new(0.66f, 0.61f, 0.82f)),
        (6.5f, new(0.98f, 0.84f, 0.84f)),
        (8f, new(1f, 0.96f, 0.92f)),
        (10f, Vector3.One),
        (16f, Vector3.One),
        (18f, new(1f, 0.86f, 0.77f)),
        (19.2f, new(0.96f, 0.70f, 0.71f)),
        (20.3f, new(0.62f, 0.54f, 0.82f)),
        (21.5f, new(0.46f, 0.48f, 0.74f)),
        (23.5f, new(0.34f, 0.40f, 0.66f)),
        (24f, new(0.34f, 0.40f, 0.66f))
    ];

    /// <summary>Colour that everything is multiplied by. One leaves it as it is.</summary>
    public static Vector3 GetLight(float hour)
    {
        var next = Math.Max(1, Array.FindIndex(Lights, light => light.Hour >= hour));
        var (startHour, start) = Lights[next - 1];
        var (endHour, end) = Lights[next];

        return Vector3.SmoothStep(start, end, (hour - startHour) / (endHour - startHour));
    }

    /// <summary>From 0 in broad daylight to 1 at night.</summary>
    public static float GetDarkness(float hour)
    {
        var light = GetLight(hour);
        var brightness = (light.X + light.Y + light.Z) / 3f;

        return MathHelper.Clamp((1f - brightness) / (1f - DarkBrightness), 0f, 1f);
    }

    /// <summary>Shadows turn after the sun by day and after the moon by night.</summary>
    /// <returns>How far to the right they lean relative to the height of the object, and their strength from 0 to 1.</returns>
    public static (float Lean, float Strength) GetShadow(float hour)
    {
        var isSunUp = hour is > SunUp and < SunDown;
        var (up, down) = isSunUp ? (SunUp, SunDown) : (MoonUp, MoonDown);
        var way = MathHelper.Clamp(((isSunUp || hour > SunDown ? hour : hour + 24f) - up) / (down - up), 0f, 1f);
        var height = MathF.Sin(way * MathHelper.Pi);
        var strength = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(height / LowLight, 0f, 1f));

        return (MathHelper.Lerp(-MaxLean, MaxLean, way), isSunUp ? strength : strength * MoonShadow);
    }
}
