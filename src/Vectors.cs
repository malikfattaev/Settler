using Microsoft.Xna.Framework;

namespace Settler;

public static class Vectors
{
    /// <summary>Moves the vector to another one, but not farther than the given distance.</summary>
    public static Vector2 Approach(this Vector2 current, Vector2 target, float maxChange)
    {
        var change = target - current;

        return change.Length() <= maxChange ? target : current + Vector2.Normalize(change) * maxChange;
    }

    /// <summary>The same way with the length of one, or zero if there is no way.</summary>
    public static Vector2 ToUnit(this Vector2 way)
    {
        return way == Vector2.Zero ? Vector2.Zero : Vector2.Normalize(way);
    }
}
