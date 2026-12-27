using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Settler.Interface;

/// <summary>A frame of any size: corners keep their shape, edges and the middle stretch. The texture has a column for every look.</summary>
public class NineSlice(Texture2D texture, int width, int border)
{
    public void Draw(SpriteBatch spriteBatch, Rectangle area, Color color, int look = 0)
    {
        for (var row = 0; row < 3; row++)
        {
            for (var column = 0; column < 3; column++)
            {
                var (sourceX, sourceWidth) = GetSpan(column, width);
                var (sourceY, sourceHeight) = GetSpan(row, texture.Height);
                var (x, partWidth) = GetSpan(column, area.Width);
                var (y, partHeight) = GetSpan(row, area.Height);

                spriteBatch.Draw(
                    texture,
                    new Rectangle(area.X + x, area.Y + y, partWidth, partHeight),
                    new Rectangle(look * width + sourceX, sourceY, sourceWidth, sourceHeight),
                    color);
            }
        }
    }

    private (int Start, int Length) GetSpan(int part, int length)
    {
        return part switch
        {
            0 => (0, border),
            1 => (border, length - border * 2),
            _ => (length - border, border)
        };
    }
}
