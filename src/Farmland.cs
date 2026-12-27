using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>
/// Tilled soil. Tiles join into patches of any shape: every quarter of a tile is drawn by itself and looks only at the three tiles around its corner.
/// The texture has a row for every variant and a column for every shape of every quarter.
/// </summary>
public class Farmland
{
    /// <summary>Colours of the clods of soil that fly off the ground.</summary>
    public static readonly Color[] Clods = [new(205, 164, 125), new(177, 134, 100), new(151, 112, 85)];

    private const int QuarterSize = TileGrid.TileSize / 2;

    // Kept apart from the seeds of the grass and the forest.
    private const int VariantSeed = 200;

    // Sides of the tile that the quarters touch, in the order of the texture.
    private static readonly Point[] Quarters = [new(-1, -1), new(1, -1), new(-1, 1), new(1, 1)];

    private readonly Texture2D _texture;
    private readonly int _variantCount;
    private readonly HashSet<Point> _tiles = [];

    public Farmland(ContentManager content)
    {
        _texture = content.Load<Texture2D>("Ground/Soil");
        _variantCount = _texture.Height / QuarterSize;
    }

    // The order matches the texture.
    private enum Shape
    {
        OuterCorner,
        HorizontalEdge,
        VerticalEdge,
        InnerCorner,
        Whole
    }

    /// <summary>Whether any tile in the area is tilled.</summary>
    public bool Overlaps(Rectangle area)
    {
        return _tiles.Any(tile => TileGrid.GetArea(tile).Intersects(area));
    }

    public bool IsTilled(Point tile)
    {
        return _tiles.Contains(tile);
    }

    public void Till(Point tile)
    {
        _tiles.Add(tile);
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle visibleArea)
    {
        var first = TileGrid.GetTile(visibleArea.Location.ToVector2());
        var last = TileGrid.GetTile((visibleArea.Location + visibleArea.Size).ToVector2());

        for (var row = first.Y; row <= last.Y; row++)
        {
            for (var column = first.X; column <= last.X; column++)
            {
                var tile = new Point(column, row);

                if (IsTilled(tile))
                    DrawTile(spriteBatch, tile);
            }
        }
    }

    private void DrawTile(SpriteBatch spriteBatch, Point tile)
    {
        var corner = TileGrid.GetArea(tile).Location;
        var variant = (int)(Noise.At(tile.X, tile.Y, VariantSeed) * _variantCount);

        for (var quarter = 0; quarter < Quarters.Length; quarter++)
        {
            var side = Quarters[quarter];
            var column = quarter * ((int)Shape.Whole + 1) + (int)GetShape(tile, side);
            var source = new Rectangle(column * QuarterSize, variant * QuarterSize, QuarterSize, QuarterSize);
            var offset = (side + new Point(1)) / new Point(2) * new Point(QuarterSize);

            spriteBatch.Draw(_texture, (corner + offset).ToVector2(), source, Color.White);
        }
    }

    private Shape GetShape(Point tile, Point side)
    {
        var hasBeside = IsTilled(tile + new Point(side.X, 0));
        var hasAcross = IsTilled(tile + new Point(0, side.Y));

        return (hasBeside, hasAcross) switch
        {
            (false, false) => Shape.OuterCorner,
            (true, false) => Shape.HorizontalEdge,
            (false, true) => Shape.VerticalEdge,
            _ => IsTilled(tile + side) ? Shape.Whole : Shape.InnerCorner
        };
    }
}
