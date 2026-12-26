using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>Endless lawn. Relies on a wrapping sampler to repeat the texture across the world.</summary>
public class Ground
{
    private readonly Texture2D _lawn;

    public Ground(ContentManager content)
    {
        _lawn = content.Load<Texture2D>("Ground/Lawn");
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle area)
    {
        spriteBatch.Draw(_lawn, area, area, Color.White);
    }
}
