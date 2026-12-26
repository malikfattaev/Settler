using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>Thickets of tall grass growing over the lawn, one tuft per grid cell.</summary>
public class TallGrass
{
    // Share of the world covered by thickets and share of tufts in bloom, from 0 to 1.
    private const float Coverage = 0.55f;
    private const float FlowerChance = 0.04f;

    private const float ThicketSize = 90f;
    private const float EdgeDetailSize = 22f;
    private const float EdgeDetailWeight = 0.3f;

    // Angle in radians at the strongest wind.
    private const float MaxLean = 0.3f;

    private static readonly Point CellSize = new(12, 8);
    private static readonly Vector2 MaxScatter = new(5, 3);
    private static readonly Point TuftSize = new(24, 20);
    private static readonly Vector2 RootOrigin = new(12, 20);

    private readonly Texture2D _texture;
    private readonly int _variantCount;

    public TallGrass(ContentManager content)
    {
        _texture = content.Load<Texture2D>("Ground/TallGrass");
        _variantCount = _texture.Width / TuftSize.X;
    }

    private enum Seed
    {
        Thicket,
        EdgeDetail,
        Variant,
        Flower,
        ScatterX,
        ScatterY
    }

    /// <summary>Draws tufts rooted above the given depth, farther from the viewer.</summary>
    public void DrawBehind(SpriteBatch spriteBatch, Rectangle area, float depth, Wind wind)
    {
        DrawRows(spriteBatch, area, FloorDivide(area.Top, CellSize.Y), LastRowBehind(depth), wind);
    }

    /// <summary>Draws tufts rooted below the given depth, closer to the viewer.</summary>
    public void DrawInFront(SpriteBatch spriteBatch, Rectangle area, float depth, Wind wind)
    {
        DrawRows(spriteBatch, area, LastRowBehind(depth) + 1, FloorDivide(area.Bottom + TuftSize.Y, CellSize.Y), wind);
    }

    private static int LastRowBehind(float depth)
    {
        return (int)MathF.Floor(depth / CellSize.Y);
    }

    private static int FloorDivide(int value, int divisor)
    {
        return (int)MathF.Floor((float)value / divisor);
    }

    private static bool Grows(Vector2 position)
    {
        var density = MathHelper.Lerp(
            Noise.Smooth(position, ThicketSize, (int)Seed.Thicket),
            Noise.Smooth(position, EdgeDetailSize, (int)Seed.EdgeDetail),
            EdgeDetailWeight);

        return density < Coverage;
    }

    private void DrawRows(SpriteBatch spriteBatch, Rectangle area, int firstRow, int lastRow, Wind wind)
    {
        var firstColumn = FloorDivide(area.Left - TuftSize.X, CellSize.X);
        var lastColumn = FloorDivide(area.Right + TuftSize.X, CellSize.X);

        for (var row = firstRow; row <= lastRow; row++)
        {
            for (var column = firstColumn; column <= lastColumn; column++)
                DrawTuft(spriteBatch, column, row, wind);
        }
    }

    private void DrawTuft(SpriteBatch spriteBatch, int column, int row, Wind wind)
    {
        var position = new Vector2(column * CellSize.X, row * CellSize.Y);

        if (!Grows(position))
            return;

        // Uneven placement hides the grid.
        var scatter = new Vector2(
            Noise.At(column, row, (int)Seed.ScatterX) - 0.5f,
            Noise.At(column, row, (int)Seed.ScatterY) - 0.5f);
        position = Vector2.Round(position + scatter * 2f * MaxScatter);

        var variant = (int)(Noise.At(column, row, (int)Seed.Variant) * _variantCount);
        var isFlowering = Noise.At(column, row, (int)Seed.Flower) < FlowerChance;
        var source = new Rectangle(new Point(variant, isFlowering ? 1 : 0) * TuftSize, TuftSize);
        var angle = wind.GetLean(position) * MaxLean;

        spriteBatch.Draw(_texture, position, source, Color.White, angle, RootOrigin, 1f, SpriteEffects.None, 0f);
    }
}
