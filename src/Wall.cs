using System;
using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>A straight piece of a wall on the ground.</summary>
/// <param name="Joints">Sides where the wall goes on. Nobody can be pushed out there.</param>
public readonly record struct Wall(Vector2 Min, Vector2 Max, Sides Joints)
{
    // Up to this distance from the wall things only touch.
    private const float ContactTolerance = 0.001f;

    /// <summary>Moves a body out of the wall and takes away the speed it had towards it, so it slides along.</summary>
    /// <param name="bodyRadii">Half size of the space the body takes on the ground.</param>
    /// <returns>False if the body was already outside.</returns>
    public bool PushOut(ref Vector2 position, ref Vector2 velocity, Vector2 bodyRadii)
    {
        var toMin = position - (Min - bodyRadii);
        var toMax = Max + bodyRadii - position;

        if (MathF.Min(MathF.Min(toMin.X, toMin.Y), MathF.Min(toMax.X, toMax.Y)) <= ContactTolerance)
            return false;

        ReadOnlySpan<(Sides Side, float Distance, Vector2 Way)> exits =
        [
            (Sides.Left, toMin.X, -Vector2.UnitX),
            (Sides.Right, toMax.X, Vector2.UnitX),
            (Sides.Up, toMin.Y, -Vector2.UnitY),
            (Sides.Down, toMax.Y, Vector2.UnitY)
        ];

        var shortest = float.MaxValue;
        var way = Vector2.Zero;

        foreach (var exit in exits)
        {
            if (Joints.HasFlag(exit.Side) || exit.Distance >= shortest)
                continue;

            shortest = exit.Distance;
            way = exit.Way;
        }

        if (way == Vector2.Zero)
            return false;

        position += way * shortest;
        velocity -= way * MathF.Min(Vector2.Dot(velocity, way), 0f);

        return true;
    }

    /// <summary>Whether the straight way between the points goes through the wall.</summary>
    public bool Crosses(Vector2 from, Vector2 to)
    {
        var way = to - from;
        var (enter, leave) = (0f, 1f);

        return Clip(from.X, way.X, Min.X, Max.X, ref enter, ref leave) && Clip(from.Y, way.Y, Min.Y, Max.Y, ref enter, ref leave);
    }

    /// <summary>Leaves only the part of the way between the borders.</summary>
    /// <returns>False if nothing is left.</returns>
    private static bool Clip(float start, float way, float min, float max, ref float enter, ref float leave)
    {
        if (way == 0f)
            return start >= min && start <= max;

        var first = (min - start) / way;
        var second = (max - start) / way;

        enter = MathF.Max(enter, MathF.Min(first, second));
        leave = MathF.Min(leave, MathF.Max(first, second));

        return enter <= leave;
    }
}
