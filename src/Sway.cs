using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>Makes plants swing in place when somebody walks through them.</summary>
public class Sway
{
    // Swinging in radians per second and its delay between neighbouring plants in radians per pixel.
    private const float Frequency = 10f;
    private const float Delay = 0.05f;

    // Strength gained with every pixel per second of the walker's speed.
    private const float StrengthPerSpeed = 0.009f;

    // Only plants in motion are tracked, the rest stand still.
    private readonly Dictionary<Point, Plant> _movingPlants = new();

    private readonly Vector2 _reach;

    private float _phase;

    /// <param name="reach">Half size of the area around the feet where plants are touched.</param>
    public Sway(Vector2 reach)
    {
        _reach = reach;
    }

    /// <summary>Lean of the plant in the given cell: around -1 when far to the left, around 1 when far to the right.</summary>
    public float GetLean(Point cell)
    {
        return _movingPlants.TryGetValue(cell, out var plant) ? plant.Spring.Value : 0f;
    }

    /// <summary>Swings the plants around the walkers. The faster they move, the stronger the swing.</summary>
    /// <param name="findPlants">Gives cells and roots of the plants near the feet.</param>
    public void Update(float elapsed, IReadOnlyCollection<Walker> walkers, Func<Vector2, IEnumerable<(Point Cell, Vector2 Root)>> findPlants)
    {
        _phase = (_phase + Frequency * elapsed) % MathHelper.TwoPi;

        foreach (var walker in walkers.Where(walker => walker.Speed > 0f))
        {
            foreach (var (cell, root) in findPlants(walker.Feet))
            {
                if (GetTouch(root, walker.Feet) > 0f)
                    _movingPlants.TryAdd(cell, new Plant(root, new Spring()));
            }
        }

        foreach (var (cell, plant) in _movingPlants)
        {
            var push = GetPush(plant.Root, walkers);
            plant.Spring.Update(push, elapsed);

            if (push == 0f && plant.Spring.IsAtRest)
                _movingPlants.Remove(cell);
        }
    }

    /// <summary>How close the feet are to a plant, from 0 when out of reach to 1 when right on it.</summary>
    private float GetTouch(Vector2 root, Vector2 feet)
    {
        return MathF.Max(0f, 1f - ((root - feet) / _reach).Length());
    }

    private float GetPush(Vector2 root, IReadOnlyCollection<Walker> walkers)
    {
        var strength = walkers.Max(walker => MathF.Sqrt(GetTouch(root, walker.Feet)) * walker.Speed) * StrengthPerSpeed;

        return strength * MathF.Sin(_phase - root.X * Delay);
    }

    private readonly record struct Plant(Vector2 Root, Spring Spring);
}
