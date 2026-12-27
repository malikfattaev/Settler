using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Settler.Items;

namespace Settler;

/// <summary>A kind of object that stands in the world. Its texture has a column for every look and a row for every lean from left to right.</summary>
public class PropKind
{
    // Empty rows of the texture below the object.
    private const int BaseMargin = 3;

    // Rows of the trunk that stay in the ground when a tree falls.
    private const int StumpHeight = 12;

    private readonly Texture2D _texture;
    private readonly Point _size;
    private readonly Vector2 _origin;
    private readonly int _maxLean;
    private readonly Rectangle? _crown;

    /// <param name="footprint">Half size of the part that touches the ground.</param>
    /// <param name="crown">Part of the texture that rises over whoever stands behind. Low objects have none.</param>
    /// <param name="maxLean">How many pixels the top of a soft object can lean to a side.</param>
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

    /// <summary>Solid objects stop whoever walks into them.</summary>
    public bool IsSolid { get; init; } = true;

    /// <summary>Whether the object leans when somebody walks through it.</summary>
    public bool CanSway => _maxLean > 0;

    public Vector2 Footprint { get; }

    public bool HasCrown => _crown is not null;

    /// <summary>How high the object rises over its root.</summary>
    public float Height => _origin.Y;

    public Material Material { get; init; }

    /// <summary>How many blows it takes to break the object. Zero if it can't be broken.</summary>
    public int Toughness { get; init; }

    /// <summary>What the object gives to whoever breaks it.</summary>
    public ItemStack[] Yield { get; init; } = [];

    /// <summary>What stays in place of the broken object, with the same variants.</summary>
    public PropKind Remains { get; init; }

    /// <summary>What can be taken from the object with bare hands.</summary>
    public ItemStack[] Pickings { get; init; } = [];

    /// <summary>What the object turns into when everything is picked, with the same variants.</summary>
    public PropKind Picked { get; init; }

    public bool IsGatherable => Pickings.Length > 0;

    /// <summary>Colours of the bits that fly off when the object is hit.</summary>
    public Color[] Chips { get; init; } = [];

    /// <summary>Colours of the leaves that fall when the object is hit.</summary>
    public Color[] Leaves { get; init; } = [];

    /// <summary>Whether the crown of an object with the given root rises over a part of the area.</summary>
    public bool Covers(Rectangle area, Vector2 root)
    {
        if (_crown is not { } crown)
            return false;

        crown.Offset(root - _origin);

        return crown.Intersects(area);
    }

    /// <summary>Whether the picture of an object with the given root takes the point.</summary>
    public bool Contains(Vector2 point, Vector2 root)
    {
        return new Rectangle((root - _origin).ToPoint(), _size).Contains(point);
    }

    /// <summary>Whether the point is on the solid part of the object: on the trunk if it has a crown, anywhere on the picture if not.</summary>
    public bool ContainsSolidPart(Vector2 point, Vector2 root)
    {
        var isOnTrunk = MathF.Abs(point.X - root.X) <= Footprint.X && !Covers(new Rectangle(point.ToPoint(), new Point(1)), root);

        return Contains(point, root) && (!HasCrown || isOnTrunk);
    }

    /// <param name="lean">From -1, all the way to the left, to 1, all the way to the right.</param>
    /// <param name="angle">Turn around the root, clockwise in radians.</param>
    public void Draw(SpriteBatch spriteBatch, Vector2 root, int variant, float lean, float angle, Color color, float layerDepth)
    {
        var leanRow = Math.Clamp((int)MathF.Round(lean * _maxLean), -_maxLean, _maxLean) + _maxLean;
        var source = new Rectangle(new Point(variant, leanRow) * _size, _size);

        spriteBatch.Draw(_texture, root, source, color, angle, _origin, 1f, SpriteEffects.None, layerDepth);
    }

    /// <summary>Draws a cut tree without its stump, turned around the cut.</summary>
    /// <param name="angle">Clockwise in radians.</param>
    public void DrawFalling(SpriteBatch spriteBatch, Vector2 root, int variant, float angle, Color color, float layerDepth)
    {
        var source = new Rectangle(variant * _size.X, 0, _size.X, _size.Y - BaseMargin - StumpHeight);
        var pivot = new Vector2(_origin.X, source.Height);

        spriteBatch.Draw(_texture, root + pivot - _origin, source, color, angle, pivot, 1f, SpriteEffects.None, layerDepth);
    }
}
