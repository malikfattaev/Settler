using Microsoft.Xna.Framework;

namespace Settler;

/// <summary>Sorting for <see cref="Microsoft.Xna.Framework.Graphics.SpriteSortMode.FrontToBack"/>: lower on the screen means closer.</summary>
public static class DepthOrder
{
    // Covers objects rooted off screen whose tops are still visible.
    private const float Margin = 512f;

    // Gives objects rooted on the same line a constant order.
    private const float ColumnWeight = 0.001f;

    /// <summary>Layer depth, from 0 to 1, of an object that touches the ground at the given point.</summary>
    public static float At(Vector2 ground, Rectangle visibleArea)
    {
        var offset = ground - visibleArea.Location.ToVector2();

        return (offset.Y + offset.X * ColumnWeight + Margin) / (visibleArea.Height + Margin * 2f);
    }
}
