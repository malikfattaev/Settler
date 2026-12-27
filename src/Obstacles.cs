using System.Linq;
using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>Everything in the world that stops whoever walks into it.</summary>
public class Obstacles(Forest forest, Structures structures)
{
    private const int CollisionPasses = 4;

    /// <summary>Moves a body out of solid things, so it slides along them.</summary>
    /// <returns>False if the body is squeezed and there is no free place right next to it.</returns>
    public bool TryPushOut(ref Vector2 position, ref Vector2 velocity, Vector2 bodyRadii)
    {
        for (var pass = 0; pass < CollisionPasses; pass++)
        {
            var isFree = true;

            foreach (var solid in forest.GetSolids(position).Concat(structures.Solids))
                isFree &= !solid.PushOut(ref position, ref velocity, bodyRadii);

            if (isFree)
                return true;
        }

        return false;
    }
}
