using System;
using System.Collections.Generic;
using System.Linq;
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

    // How far around an area tufts are removed to keep it clear. They stand up, so those below hide the most.
    private const int ClearMargin = 9;
    private const int ClearMarginBelow = 13;

    private static readonly Point CellSize = new(12, 8);
    private static readonly Vector2 MaxScatter = new(5, 3);
    private static readonly Point TuftSize = new(32, 20);
    private static readonly Vector2 RootOrigin = new(16, 20);

    // Half size of the area around the feet where tufts are touched.
    private static readonly Vector2 TouchReach = new(24, 15);

    // Half size of the area where tufts are pulled out at once.
    private static readonly Vector2 PullReach = new(13, 9);

    private readonly Texture2D _texture;
    private readonly int _variantCount;

    private readonly Sway _sway = new(TouchReach);

    // Tufts pulled out by the hero.
    private readonly HashSet<Point> _pulled = new();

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

    /// <summary>Sways the tufts around the walkers.</summary>
    public void Update(float elapsed, IReadOnlyCollection<Walker> walkers)
    {
        _sway.Update(elapsed, walkers, feet => GetTuftsAround(feet, TouchReach));
    }

    /// <summary>Whether there is something to pull out around the given place.</summary>
    public bool CanPull(Vector2 place)
    {
        return GetTuftsAround(place, PullReach).Any();
    }

    /// <summary>Pulls out the tufts around the given place for good.</summary>
    public void Pull(Vector2 place)
    {
        _pulled.UnionWith(GetTuftsAround(place, PullReach).Select(tuft => tuft.Cell));
    }

    /// <summary>Removes the tufts that grow in the given area or hang over it.</summary>
    /// <returns>Whether there was any grass in the area itself.</returns>
    public bool Clear(Rectangle area)
    {
        var cleared = new Rectangle(
            area.X - ClearMargin,
            area.Y,
            area.Width + ClearMargin * 2,
            area.Height + ClearMarginBelow);
        var tufts = GetTufts(cleared).ToArray();

        _pulled.UnionWith(tufts.Select(tuft => tuft.Cell));

        return tufts.Any(tuft => area.Contains(tuft.Root));
    }

    /// <summary>Whether tufts stand in the given area.</summary>
    public bool StandsIn(Rectangle area)
    {
        return GetTufts(area).Any();
    }

    /// <summary>Whether tall grass covers the given place of the untouched world.</summary>
    public static bool GrowsAt(Vector2 position)
    {
        return Grows(ToCell(position));
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle visibleArea)
    {
        var first = ToCell(visibleArea.Location.ToVector2() - new Vector2(TuftSize.X, MaxScatter.Y));
        var last = ToCell((visibleArea.Location + visibleArea.Size + TuftSize).ToVector2() + MaxScatter);

        for (var row = first.Y; row <= last.Y; row++)
        {
            for (var column = first.X; column <= last.X; column++)
            {
                var cell = new Point(column, row);

                if (Stands(cell))
                    DrawTuft(spriteBatch, cell, visibleArea);
            }
        }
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

    private bool Stands(Point cell)
    {
        return Grows(cell) && !_pulled.Contains(cell);
    }

    /// <summary>Tufts rooted in the oval with the given half size.</summary>
    private IEnumerable<(Point Cell, Vector2 Root)> GetTuftsAround(Vector2 center, Vector2 reach)
    {
        var corner = (center - reach).ToPoint();
        var area = new Rectangle(corner, (center + reach).ToPoint() + new Point(1) - corner);

        return GetTufts(area).Where(tuft => ((tuft.Root - center) / reach).LengthSquared() < 1f);
    }

    private IEnumerable<(Point Cell, Vector2 Root)> GetTufts(Rectangle area)
    {
        var first = ToCell(area.Location.ToVector2() - MaxScatter);
        var last = ToCell((area.Location + area.Size).ToVector2() + MaxScatter);

        for (var row = first.Y; row <= last.Y; row++)
        {
            for (var column = first.X; column <= last.X; column++)
            {
                var cell = new Point(column, row);

                if (Stands(cell) && area.Contains(GetRoot(cell)))
                    yield return (cell, GetRoot(cell));
            }
        }
    }

    private void DrawTuft(SpriteBatch spriteBatch, Point cell, Rectangle visibleArea)
    {
        var root = GetRoot(cell);
        var variant = (int)(GetRandom(cell, Seed.Variant) * _variantCount);
        var isFlowering = GetRandom(cell, Seed.Flower) < FlowerChance;
        var lean = Math.Clamp((int)MathF.Round(_sway.GetLean(cell) * MaxLean), -MaxLean, MaxLean);
        var frame = lean + MaxLean + (isFlowering ? LeanCount : 0);
        var source = new Rectangle(new Point(variant, frame) * TuftSize, TuftSize);

        spriteBatch.Draw(_texture, root, source, Color.White, 0f, RootOrigin, 1f, SpriteEffects.None, DepthOrder.At(root, visibleArea));
    }
}
