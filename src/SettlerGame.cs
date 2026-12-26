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
    private Sunlight _sunlight;
    private Wind _wind;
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
        _sunlight = new Sunlight(Content);
        _wind = new Wind();
        _camera = new Camera(GraphicsDevice.Viewport.Bounds.Size, _hero.Center);
    }

    protected override void Update(GameTime gameTime)
    {
        var keyboard = Keyboard.GetState();
        var elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;

        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || keyboard.IsKeyDown(Keys.Escape))
            Exit();

        _hero.Update(elapsed, keyboard);
        _sunlight.Update(elapsed);
        _wind.Update(elapsed);
        _camera.Follow(_hero.Center, elapsed);

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        var visibleArea = _camera.VisibleArea;
        var transform = _camera.Transform * _canvas.Transform;

        _canvas.Begin();

        _spriteBatch.Begin(samplerState: SamplerState.PointWrap, transformMatrix: transform);
        _ground.Draw(_spriteBatch, visibleArea);
        _spriteBatch.End();

        _spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: transform);
        _tallGrass.DrawBehind(_spriteBatch, visibleArea, _hero.Feet.Y, _wind);
        _hero.Draw(_spriteBatch);
        _tallGrass.DrawInFront(_spriteBatch, visibleArea, _hero.Feet.Y, _wind);
        _spriteBatch.End();

        // The shadow falls towards the viewer, so it also covers the grass in front of the hero.
        _spriteBatch.Begin(
            samplerState: SamplerState.PointClamp,
            rasterizerState: RasterizerState.CullNone,
            transformMatrix: Sunlight.CastShadowFrom(_hero.Feet) * transform);
        _hero.DrawShadow(_spriteBatch);
        _spriteBatch.End();

        _canvas.End(_spriteBatch);

        _sunlight.Draw(_spriteBatch, visibleArea, _camera.Transform);

        base.Draw(gameTime);
    }
}
