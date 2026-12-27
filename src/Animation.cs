using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>A sprite sheet with one row per <see cref="Direction"/>.</summary>
public class Animation
{
    private readonly Texture2D _texture;
    private readonly Point _frameSize;
    private readonly Vector2 _origin;
    private readonly int _frameCount;

    /// <param name="origin">Point of a frame that is placed at the drawn position.</param>
    public Animation(Texture2D texture, Point frameSize, Vector2 origin, float frameLength)
    {
        _texture = texture;
        _frameSize = frameSize;
        _origin = origin;
        _frameCount = texture.Width / frameSize.X;
        Length = _frameCount * frameLength;
    }

    /// <summary>Length of all the frames together, in the units its frames are measured in: seconds or travelled pixels.</summary>
    public float Length { get; }

    /// <param name="progress">Position in the sheet, from 0 to 1.</param>
    public void Draw(SpriteBatch spriteBatch, Vector2 position, Direction direction, float progress, Color color, float layerDepth)
    {
        var frame = Math.Min((int)(progress * _frameCount), _frameCount - 1);
        var source = new Rectangle(new Point(frame, (int)direction) * _frameSize, _frameSize);

        spriteBatch.Draw(_texture, position, source, color, 0f, _origin, 1f, SpriteEffects.None, layerDepth);
    }
}
