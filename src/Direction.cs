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

    /// <summary>The direction turned clockwise by the given number of eighths of a circle.</summary>
    public static Direction Turn(this Direction direction, int eighths)
    {
        return Circle[(Array.IndexOf(Circle, direction) + eighths + Circle.Length) % Circle.Length];
    }

    /// <summary>Eighths of a circle from one direction to another, clockwise. From -3 to 4.</summary>
    public static int GetTurn(Direction from, Direction to)
    {
        var turn = (Array.IndexOf(Circle, to) - Array.IndexOf(Circle, from) + Circle.Length) % Circle.Length;

        return turn > Circle.Length / 2 ? turn - Circle.Length : turn;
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
