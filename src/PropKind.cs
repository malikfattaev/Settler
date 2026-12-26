using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>A kind of object that stands in the world. Its texture has a column for every look and a row for every lean from left to right.</summary>
public class PropKind
{
    // Empty rows of the texture below the object.
    private const int BaseMargin = 3;

    private readonly Texture2D _texture;
    private readonly Point _size;
    private readonly Vector2 _origin;
    private readonly int _maxLean;
    private readonly Rectangle? _crown;

    /// <param name="footprint">Half size of the part that touches the ground.</param>
    /// <param name="crown">Part of the texture that rises over whoever stands behind. Low objects have none.</param>
    /// <param name="maxLean">How many pixels the top of a soft object can lean to a side. Zero for solid objects.</param>
    public PropKind(Texture2D texture, int width, Vector2 footprint, Rectangle? crown = null, int maxLean = 0)
    {
        _texture = texture;
        _maxLean = maxLean;
        _crown = crown;
        _size = new Point(width, texture.Height / (maxLean * 2 + 1));
        _origin = new Vector2(width / 2, _size.Y - BaseMargin - footprint.Y);

        VariantCount = texture.Width / width;
        Footprint = footprint;
    }

    public int VariantCount { get; }

    /// <summary>Solid objects stop whoever walks into them, soft ones lean and let through.</summary>
    public bool IsSolid => _maxLean == 0;

    public Vector2 Footprint { get; }

    /// <summary>Whether the crown of an object with the given root rises over a part of the area.</summary>
    public bool Covers(Rectangle area, Vector2 root)
    {
        if (_crown is not { } crown)
            return false;

        crown.Offset(root - _origin);

        return crown.Intersects(area);
    }

    /// <param name="lean">From -1, all the way to the left, to 1, all the way to the right.</param>
    public void Draw(SpriteBatch spriteBatch, Vector2 root, int variant, float lean, Color color, float layerDepth)
    {
        var leanRow = Math.Clamp((int)MathF.Round(lean * _maxLean), -_maxLean, _maxLean) + _maxLean;
        var source = new Rectangle(new Point(variant, leanRow) * _size, _size);

        spriteBatch.Draw(_texture, root, source, color, 0f, _origin, 1f, SpriteEffects.None, layerDepth);
    }
}
