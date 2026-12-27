using System;
using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>Facing direction. The order matches the rows of a sprite sheet.</summary>
public enum Direction
{
    Down,
    Left,
    Right,
    Up,
    DownLeft,
    DownRight,
    UpLeft,
    UpRight
}

public static class Directions
{
    // Clockwise on the screen, starting from the right.
    private static readonly Direction[] Circle =
    [
        Direction.Right, Direction.DownRight, Direction.Down, Direction.DownLeft,
        Direction.Left, Direction.UpLeft, Direction.Up, Direction.UpRight
    ];

    /// <summary>Direction closest to the given way on the screen.</summary>
    public static Direction Along(Vector2 way)
    {
        var turn = (int)MathF.Round(MathF.Atan2(way.Y, way.X) / MathHelper.TwoPi * Circle.Length);

        return Circle[(turn + Circle.Length) % Circle.Length];
    }

    /// <summary>One step in the direction on the screen.</summary>
    public static Vector2 ToVector(this Direction direction)
    {
        var angle = Array.IndexOf(Circle, direction) * MathHelper.TwoPi / Circle.Length;

        return new Vector2(MathF.Cos(angle), MathF.Sin(angle));
    }

    /// <summary>The same side, but with the face to the viewer.</summary>
    public static Direction TurnToViewer(this Direction direction)
    {
        return direction switch
        {
            Direction.Up => Direction.Down,
            Direction.UpLeft => Direction.DownLeft,
            Direction.UpRight => Direction.DownRight,
            _ => direction
        };
    }
}
