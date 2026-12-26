using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>A looping sprite sheet with one row per <see cref="Direction"/>.</summary>
public class Animation
{
    private readonly Texture2D _texture;
    private readonly Point _frameSize;
    private readonly int _frameCount;

    public Animation(Texture2D texture, Point frameSize, float frameLength)
    {
        _texture = texture;
        _frameSize = frameSize;
        _frameCount = texture.Width / frameSize.X;
        Length = _frameCount * frameLength;
    }

    /// <summary>Length of the full loop, in the units its frames are measured in: seconds or travelled pixels.</summary>
    public float Length { get; }

    /// <param name="progress">Position in the loop, from 0 to 1.</param>
    public void Draw(SpriteBatch spriteBatch, Vector2 position, Vector2 origin, Direction direction, float progress, Color color, float layerDepth)
    {
        var frame = Math.Min((int)(progress * _frameCount), _frameCount - 1);
        var source = new Rectangle(new Point(frame, (int)direction) * _frameSize, _frameSize);

        spriteBatch.Draw(_texture, position, source, color, 0f, origin, 1f, SpriteEffects.None, layerDepth);
    }
}
