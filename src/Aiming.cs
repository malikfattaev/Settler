using System;
using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>Decides what the hero can reach and what the pointer is meant for.</summary>
public static class Aiming
{
    // The ground is seen at an angle, so distances up and down the screen look shorter than they are.
    private const float DepthStretch = 1.6f;

    // How far from the aim, as a cosine, a thing can be to be hit.
    private const float Precision = 0.6f;

    /// <summary>Distance over the ground from the feet to the edge of the thing.</summary>
    public static float GetGap(Oval thing, Vector2 feet)
    {
        return ((thing.Center - feet) * new Vector2(1f, DepthStretch)).Length() - thing.Radii.X;
    }

    /// <summary>Whether one way goes inside the arc around another.</summary>
    /// <param name="arc">Full width of the arc, in degrees.</param>
    public static bool IsWithin(Vector2 way, Vector2 middle, float arc)
    {
        return Vector2.Dot(way, middle) >= MathF.Cos(MathHelper.ToRadians(arc / 2f)) * way.Length() * middle.Length();
    }

    /// <summary>Whether the aim is on the side of the thing, seen from the body or from the feet of the hero.</summary>
    public static bool IsAimedAt(Oval thing, Hero hero, Vector2 aim)
    {
        var wayToThing = thing.Center - hero.Feet;

        return IsAlong(aim - hero.Center) || IsAlong(aim - hero.Feet);

        bool IsAlong(Vector2 wayToAim) => Vector2.Dot(wayToAim, wayToThing) >= Precision * wayToAim.Length() * wayToThing.Length();
    }
}
