using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Settler;

/// <summary>Endless grass. Relies on a wrapping sampler to repeat the texture across the world.</summary>
public class Ground
{
    private readonly Texture2D _grass;

    public Ground(ContentManager content)
    {
        _grass = content.Load<Texture2D>("Ground/Grass");
    }

    public void Draw(SpriteBatch spriteBatch, Rectangle area)
    {
        spriteBatch.Draw(_grass, area, area, Color.White);
    }
}
