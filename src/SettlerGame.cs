using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Settler;

public class SettlerGame : Game
{
    private const int WindowWidth = 1280;
    private const int WindowHeight = 720;

    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private Canvas _canvas;
    private Ground _ground;
    private TallGrass _tallGrass;
    private Hero _hero;
    private Shadows _shadows;
    private Sunlight _sunlight;
    private Camera _camera;

    public SettlerGame()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = WindowWidth,
            PreferredBackBufferHeight = WindowHeight
        };
        Content.RootDirectory = "Assets";
        IsMouseVisible = true;

        // One update per displayed frame keeps the camera motion even.
        IsFixedTimeStep = false;
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _canvas = new Canvas(GraphicsDevice);
        _ground = new Ground(Content);
        _tallGrass = new TallGrass(Content);
        _hero = new Hero(Content, Vector2.Zero);
        _shadows = new Shadows(GraphicsDevice);
        _sunlight = new Sunlight(Content);
        _camera = new Camera(GraphicsDevice.Viewport.Bounds.Size, _hero.Center);
    }

    protected override void Update(GameTime gameTime)
    {
        var elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;

        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || PhysicalKeyboard.IsKeyDown(Key.Escape))
            Exit();

        _hero.Update(elapsed);
        _tallGrass.Update(elapsed, _hero.Feet, _hero.Speed);
        _sunlight.Update(elapsed);
        _camera.Follow(_hero.Center, elapsed);

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        var visibleArea = _camera.VisibleArea;
        var transform = _camera.Transform * _canvas.Transform;

        DrawShadows();

        _canvas.Begin();

        _spriteBatch.Begin(samplerState: SamplerState.PointWrap, transformMatrix: transform);
        _ground.Draw(_spriteBatch, visibleArea);
        _spriteBatch.End();

        _spriteBatch.Begin(SpriteSortMode.FrontToBack, samplerState: SamplerState.PointClamp, transformMatrix: transform);
        _tallGrass.Draw(_spriteBatch, visibleArea);
        _hero.Draw(_spriteBatch, visibleArea);
        _spriteBatch.End();

        _spriteBatch.Begin(transformMatrix: _canvas.Transform);
        _shadows.Draw(_spriteBatch);
        _spriteBatch.End();

        _canvas.End(_spriteBatch);

        _sunlight.Draw(_spriteBatch, visibleArea, _camera.Transform);

        base.Draw(gameTime);
    }

    private void DrawShadows()
    {
        _shadows.Begin();

        _spriteBatch.Begin(
            samplerState: SamplerState.PointClamp,
            rasterizerState: RasterizerState.CullNone,
            transformMatrix: Shadows.Projection * _camera.Transform);
        _hero.DrawShadow(_spriteBatch);
        _spriteBatch.End();
    }
}
