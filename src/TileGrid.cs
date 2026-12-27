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

    /// <summary>Block of tiles whose middle is the closest to the given point of the world.</summary>
    /// <param name="size">In tiles.</param>
    public static Rectangle GetBlock(Vector2 middle, Point size)
    {
        var corner = Vector2.Round(middle / TileSize - size.ToVector2() / 2f).ToPoint();

        return new Rectangle(corner * new Point(TileSize), size * new Point(TileSize));
    }

    public static Rectangle GetArea(Point tile)
    {
        return new Rectangle(tile * new Point(TileSize), new Point(TileSize));
    }
}
