using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Settler.Interface;
using Settler.Items;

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
    private Forest _forest;
    private Hero _hero;
    private Shadows _shadows;
    private Sunlight _sunlight;
    private Camera _camera;
    private GameInterface _interface;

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
        _forest = new Forest(Content);
        _hero = new Hero(Content, Vector2.Zero);
        _shadows = new Shadows(GraphicsDevice);
        _sunlight = new Sunlight(Content);
        _camera = new Camera(GraphicsDevice.Viewport.Bounds.Size, _hero.Center);
        _interface = new GameInterface(Content, _spriteBatch, _hero, CreateBackpack());
    }

    protected override void Update(GameTime gameTime)
    {
        var elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;

        // With the backpack open the key only closes it.
        var isEscapePressed = !_interface.IsBackpackOpen && PhysicalKeyboard.IsKeyPressed(Key.Escape);

        if (isEscapePressed || GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed)
            Exit();

        _interface.Update(elapsed, Mouse.GetState());
        _hero.Update(elapsed, _forest);
        _forest.Update(elapsed, _hero);
        _tallGrass.Update(elapsed, _hero.Feet, _hero.Speed);
        _sunlight.Update(elapsed);
        _camera.Follow(_hero.Center, elapsed);

        PhysicalKeyboard.EndFrame();

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        var visibleArea = _camera.VisibleArea;
        var transform = _camera.Transform * _canvas.Transform;

        DrawShadows(visibleArea);

        _canvas.Begin();

        _spriteBatch.Begin(samplerState: SamplerState.PointWrap, transformMatrix: transform);
        _ground.Draw(_spriteBatch, visibleArea);
        _spriteBatch.End();

        _spriteBatch.Begin(SpriteSortMode.FrontToBack, samplerState: SamplerState.PointClamp, transformMatrix: transform);
        _tallGrass.Draw(_spriteBatch, visibleArea);
        _forest.Draw(_spriteBatch, visibleArea);
        _hero.Draw(_spriteBatch, visibleArea);
        _hero.DrawThroughLeaves(_spriteBatch, _forest.HeroCover);
        _spriteBatch.End();

        _spriteBatch.Begin(transformMatrix: _canvas.Transform);
        _shadows.Draw(_spriteBatch);
        _spriteBatch.End();

        _canvas.End(_spriteBatch);

        _sunlight.Draw(_spriteBatch, visibleArea, _camera.Transform);

        _interface.Draw();

        base.Draw(gameTime);
    }

    private static Backpack CreateBackpack()
    {
        var backpack = new Backpack();

        foreach (var stack in ItemCatalog.StarterKit)
            backpack.TryAdd(stack);

        return backpack;
    }

    private void DrawShadows(Rectangle visibleArea)
    {
        _shadows.Begin();

        _spriteBatch.Begin(
            samplerState: SamplerState.PointClamp,
            rasterizerState: RasterizerState.CullNone,
            transformMatrix: Shadows.Projection * _camera.Transform);
        _forest.DrawShadows(_spriteBatch, visibleArea);
        _hero.DrawShadow(_spriteBatch);
        _spriteBatch.End();

        // The shade lies on the ground, not on the trees that stand over it.
        _spriteBatch.Begin(
            blendState: Shadows.Erase,
            samplerState: SamplerState.PointClamp,
            transformMatrix: _camera.Transform);
        _forest.Draw(_spriteBatch, visibleArea);
        _spriteBatch.End();
    }
}
