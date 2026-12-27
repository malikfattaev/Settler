using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>Square tiles the world is divided into for building.</summary>
public static class TileGrid
{
    public const int TileSize = 16;

    /// <summary>Tile that contains the given point of the world.</summary>
    public static Point GetTile(Vector2 position)
    {
        return Vector2.Floor(position / TileSize).ToPoint();
    }

    public static Rectangle GetArea(Point tile)
    {
        return new Rectangle(tile * new Point(TileSize), new Point(TileSize));
    }
}
