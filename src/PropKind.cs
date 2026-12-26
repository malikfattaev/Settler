using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>A kind of object that stands in the world. Its texture has a column for every look.</summary>
public class PropKind
{
    // Empty rows of the texture below the object.
    private const int BaseMargin = 3;

    private readonly Texture2D _texture;
    private readonly Point _size;
    private readonly Vector2 _origin;

    /// <param name="footprint">Half size of the solid part on the ground.</param>
    /// <param name="crown">Part of the texture that rises over whoever stands behind. Empty for low objects.</param>
    public PropKind(Texture2D texture, int width, Vector2 footprint, Rectangle crown = default)
    {
        _texture = texture;
        _size = new Point(width, texture.Height);
        _origin = new Vector2(width / 2, texture.Height - BaseMargin - footprint.Y);

        VariantCount = texture.Width / width;
        Footprint = footprint;

        crown.Offset(-_origin);
        Crown = crown;
    }

    public int VariantCount { get; }

    public Vector2 Footprint { get; }

    /// <summary>Crown relative to the root.</summary>
    public Rectangle Crown { get; }

    public void Draw(SpriteBatch spriteBatch, Vector2 root, int variant, Color color, float layerDepth)
    {
        var source = new Rectangle(new Point(variant, 0) * _size, _size);

        spriteBatch.Draw(_texture, root, source, color, 0f, _origin, 1f, SpriteEffects.None, layerDepth);
    }
}
