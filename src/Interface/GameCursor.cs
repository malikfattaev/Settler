using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Settler.Interface;

/// <summary>Cursor drawn in the style of the game. The system moves it, so it never lags behind the hand.</summary>
public class GameCursor(Texture2D picture)
{
    private MouseCursor _cursor;

    /// <param name="scale">Screen pixels in a pixel of the picture.</param>
    public void FitToScreen(int scale)
    {
        using var enlarged = Enlarge(scale);
        var previous = _cursor;

        // The tip of the arrow is the top left pixel.
        _cursor = MouseCursor.FromTexture2D(enlarged, 0, 0);
        Mouse.SetCursor(_cursor);
        previous?.Dispose();
    }

    private Texture2D Enlarge(int scale)
    {
        var source = new Color[picture.Width * picture.Height];
        picture.GetData(source);

        var width = picture.Width * scale;
        var pixels = new Color[source.Length * scale * scale];

        for (var i = 0; i < pixels.Length; i++)
            pixels[i] = source[i / width / scale * picture.Width + i % width / scale];

        var enlarged = new Texture2D(picture.GraphicsDevice, width, picture.Height * scale);
        enlarged.SetData(pixels);

        return enlarged;
    }
}
