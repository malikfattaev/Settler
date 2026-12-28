using System;
using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>Everything in the world that stops whoever walks into it.</summary>
public class Obstacles(Forest forest, Structures structures)
{
    private const int CollisionPasses = 4;

    // Free places are looked for in growing circles. In pixels.
    private const int SearchStep = 10;
    private const int SearchDistance = 200;
    private const int SearchDirections = 8;

    /// <summary>Moves a body out of solid things, so it slides along them.</summary>
    /// <returns>False if the body is squeezed and there is no free place right next to it.</returns>
    public bool TryPushOut(ref Vector2 position, ref Vector2 velocity, Vector2 bodyRadii)
    {
        for (var pass = 0; pass < CollisionPasses; pass++)
        {
            var isFree = true;

            foreach (var solid in forest.GetSolids(position))
                isFree &= !solid.PushOut(ref position, ref velocity, bodyRadii);

            isFree &= !structures.PushOut(ref position, ref velocity, bodyRadii);

            if (isFree)
                return true;
        }

        return false;
    }

    /// <summary>Whether a fence stands between the points, so nobody can reach from one to the other.</summary>
    public bool Separate(Vector2 from, Vector2 to)
    {
        return structures.Separate(from, to);
    }

    /// <summary>The nearest place where a body fits.</summary>
    /// <param name="bodyRadii">Half size of the space the body takes on the ground.</param>
    public Vector2 FindFreePlace(Vector2 start, Vector2 bodyRadii)
    {
        for (var distance = 0; distance <= SearchDistance; distance += SearchStep)
        {
            for (var i = 0; i < SearchDirections; i++)
            {
                var angle = i * MathHelper.TwoPi / SearchDirections;
                var place = start + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * distance;
                var velocity = Vector2.Zero;

                if (TryPushOut(ref place, ref velocity, bodyRadii))
                    return place;
            }
        }

        return start;
    }
}
