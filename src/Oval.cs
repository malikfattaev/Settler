using System;
using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>Space that a thing takes on the ground.</summary>
/// <param name="Radii">Half size of the oval.</param>
public readonly record struct Oval(Vector2 Center, Vector2 Radii)
{
    // Up to this distance from the edge things only touch.
    private const float ContactTolerance = 0.001f;

    public bool Overlaps(Rectangle area)
    {
        var nearest = Vector2.Clamp(Center, area.Location.ToVector2(), (area.Location + area.Size).ToVector2());

        return ((nearest - Center) / Radii).LengthSquared() < 1f;
    }

    /// <summary>Moves a body out of the oval and takes away the speed it had towards it, so it slides along.</summary>
    /// <param name="bodyRadii">Half size of the space the body takes on the ground.</param>
    /// <returns>False if the body was already outside.</returns>
    public bool PushOut(ref Vector2 position, ref Vector2 velocity, Vector2 bodyRadii)
    {
        var radii = Radii + bodyRadii;
        var offset = (position - Center) / radii;
        var distance = offset.Length();

        if (distance is 0f or >= 1f - ContactTolerance)
            return false;

        // The shortest way out of the ellipse. A longer one would drag a body that just leans on it.
        var slope = offset / distance / radii;
        var normal = Vector2.Normalize(slope);

        position += normal * (1f - distance) / slope.Length();
        velocity -= normal * MathF.Min(Vector2.Dot(velocity, normal), 0f);

        return true;
    }
}
