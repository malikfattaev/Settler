using System;
using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>Repeatable randomness: the same coordinates always give the same value from 0 to 1.</summary>
public static class Noise
{
    public static float At(int x, int y, int seed)
    {
        unchecked
        {
            var hash = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
            hash = (hash ^ (hash >> 13)) * 1103515245;
            hash = (hash ^ (hash >> 15)) * 2246822519;
            hash ^= hash >> 16;

            return (hash & 0xFFFFFF) / (float)0x1000000;
        }
    }

    /// <summary>Gradual noise for natural shapes. Larger <paramref name="scale"/> gives larger shapes.</summary>
    public static float Smooth(Vector2 position, float scale, int seed)
    {
        var x = position.X / scale;
        var y = position.Y / scale;
        var column = (int)MathF.Floor(x);
        var row = (int)MathF.Floor(y);

        var top = MathHelper.SmoothStep(At(column, row, seed), At(column + 1, row, seed), x - column);
        var bottom = MathHelper.SmoothStep(At(column, row + 1, seed), At(column + 1, row + 1, seed), x - column);

        return MathHelper.SmoothStep(top, bottom, y - row);
    }
}
