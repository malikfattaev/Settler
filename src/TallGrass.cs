using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>Thickets of tall grass growing over the lawn, one tuft per grid cell. Tufts sway when someone walks through.</summary>
public class TallGrass
{
    // Share of the world covered by thickets and share of tufts in bloom, from 0 to 1.
    private const float Coverage = 0.55f;
    private const float FlowerChance = 0.04f;

    private const float ThicketSize = 90f;
    private const float EdgeDetailSize = 22f;
    private const float EdgeDetailWeight = 0.3f;

    // The texture has a frame for every lean from left to right, in pixels the tips are shifted by.
    private const int MaxLean = 8;
    private const int LeanCount = MaxLean * 2 + 1;

    // Swaying in radians per second, its delay between neighbouring tufts in radians per pixel,
    // and the strength it gains with every pixel per second of the walker's speed.
    private const float SwaySpeed = 10f;
    private const float SwayDelay = 0.05f;
    private const float SwayPerSpeed = 0.009f;

    private static readonly Point CellSize = new(12, 8);
    private static readonly Vector2 MaxScatter = new(5, 3);
    private static readonly Point TuftSize = new(32, 20);
    private static readonly Vector2 RootOrigin = new(16, 20);

    // Half size of the area around the feet where tufts are touched.
    private static readonly Vector2 TouchReach = new(24, 15);

    private readonly Texture2D _texture;
    private readonly int _variantCount;

    // Only tufts in motion are tracked, the rest of the grass stands still.
    private readonly Dictionary<Point, Spring> _movingTufts = new();

    private float _swayPhase;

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

    /// <summary>Sways the tufts around the feet. The faster the feet move, the stronger the sway.</summary>
    public void Update(float elapsed, Vector2 feet, float speed)
    {
        _swayPhase = (_swayPhase + SwaySpeed * elapsed) % MathHelper.TwoPi;

        if (speed > 0f)
            TouchTufts(feet);

        foreach (var (cell, spring) in _movingTufts)
        {
            var sway = GetSway(cell, feet, speed);
            spring.Update(sway, elapsed);

            if (sway == 0f && spring.IsAtRest)
                _movingTufts.Remove(cell);
        }
    }

    /// <summary>Draws tufts rooted above the given depth, farther from the viewer.</summary>
    public void DrawBehind(SpriteBatch spriteBatch, Rectangle area, float depth)
    {
        DrawBetween(spriteBatch, area, area.Top, depth);
    }

    /// <summary>Draws tufts rooted below the given depth, closer to the viewer.</summary>
    public void DrawInFront(SpriteBatch spriteBatch, Rectangle area, float depth)
    {
        DrawBetween(spriteBatch, area, depth, area.Bottom + TuftSize.Y);
    }

    private static Point ToCell(Vector2 position)
    {
        return Vector2.Floor(position / CellSize.ToVector2()).ToPoint();
    }

    private static bool Grows(Point cell)
    {
        var position = (cell * CellSize).ToVector2();
        var density = MathHelper.Lerp(
            Noise.Smooth(position, ThicketSize, (int)Seed.Thicket),
            Noise.Smooth(position, EdgeDetailSize, (int)Seed.EdgeDetail),
            EdgeDetailWeight);

        return density < Coverage;
    }

    /// <summary>Root of the tuft. Uneven placement hides the grid.</summary>
    private static Vector2 GetRoot(Point cell)
    {
        var scatter = new Vector2(GetRandom(cell, Seed.ScatterX) - 0.5f, GetRandom(cell, Seed.ScatterY) - 0.5f);

        return Vector2.Round((cell * CellSize).ToVector2() + scatter * 2f * MaxScatter);
    }

    private static float GetRandom(Point cell, Seed seed)
    {
        return Noise.At(cell.X, cell.Y, (int)seed);
    }

    /// <summary>How close the feet are to a tuft, from 0 when out of reach to 1 when right on it.</summary>
    private static float GetTouch(Point cell, Vector2 feet)
    {
        var distance = ((GetRoot(cell) - feet) / TouchReach).Length();

        return MathF.Max(0f, 1f - distance);
    }

    private void TouchTufts(Vector2 feet)
    {
        var reach = TouchReach + MaxScatter;
        var first = ToCell(feet - reach);
        var last = ToCell(feet + reach);

        for (var row = first.Y; row <= last.Y; row++)
        {
            for (var column = first.X; column <= last.X; column++)
            {
                var cell = new Point(column, row);

                if (Grows(cell) && GetTouch(cell, feet) > 0f)
                    _movingTufts.TryAdd(cell, new Spring());
            }
        }
    }

    private float GetSway(Point cell, Vector2 feet, float speed)
    {
        var strength = MathF.Sqrt(GetTouch(cell, feet)) * speed * SwayPerSpeed;

        return strength * MathF.Sin(_swayPhase - GetRoot(cell).X * SwayDelay);
    }

    /// <summary>Draws tufts whose roots lie below the first depth and not lower than the second one.</summary>
    private void DrawBetween(SpriteBatch spriteBatch, Rectangle area, float minDepth, float maxDepth)
    {
        var first = ToCell(new Vector2(area.Left - TuftSize.X, minDepth - MaxScatter.Y));
        var last = ToCell(new Vector2(area.Right + TuftSize.X, maxDepth + MaxScatter.Y));

        for (var row = first.Y; row <= last.Y; row++)
        {
            for (var column = first.X; column <= last.X; column++)
            {
                var cell = new Point(column, row);

                if (!Grows(cell))
                    continue;

                var root = GetRoot(cell);

                if (root.Y > minDepth && root.Y <= maxDepth)
                    DrawTuft(spriteBatch, cell, root);
            }
        }
    }

    private void DrawTuft(SpriteBatch spriteBatch, Point cell, Vector2 root)
    {
        var variant = (int)(GetRandom(cell, Seed.Variant) * _variantCount);
        var isFlowering = GetRandom(cell, Seed.Flower) < FlowerChance;
        var bend = _movingTufts.TryGetValue(cell, out var spring) ? spring.Value : 0f;
        var lean = Math.Clamp((int)MathF.Round(bend * MaxLean), -MaxLean, MaxLean);
        var frame = lean + MaxLean + (isFlowering ? LeanCount : 0);
        var source = new Rectangle(new Point(variant, frame) * TuftSize, TuftSize);

        spriteBatch.Draw(_texture, root, source, Color.White, 0f, RootOrigin, 1f, SpriteEffects.None, 0f);
    }
}
