using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Settler;

public class SettlerGame : Game
{
    private const int Zoom = 2;

    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private Hero _hero;

    public SettlerGame()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Assets";
        IsMouseVisible = true;
    }

    private Vector2 ViewSize => GraphicsDevice.Viewport.Bounds.Size.ToVector2() / Zoom;

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _hero = new Hero(Content, ViewSize / 2);
    }

    protected override void Update(GameTime gameTime)
    {
        var keyboard = Keyboard.GetState();

        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || keyboard.IsKeyDown(Keys.Escape))
            Exit();

        _hero.Update((float)gameTime.ElapsedGameTime.TotalSeconds, keyboard, ViewSize);

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.CornflowerBlue);

        _spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: Matrix.CreateScale(Zoom));
        _hero.Draw(_spriteBatch);
        _spriteBatch.End();

        base.Draw(gameTime);
    }
}
