using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Settler.Interface;
using Settler.Items;

namespace Settler;

public class SettlerGame : Game
{
    private readonly GameSettings _settings = new();

    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private Canvas _canvas;
    private Ground _ground;
    private Farmland _farmland;
    private TallGrass _tallGrass;
    private Forest _forest;
    private Hero _hero;
    private Shadows _shadows;
    private Sunlight _sunlight;
    private TileHighlight _tileHighlight;
    private Particles _particles;
    private Drops _drops;
    private Harvesting _harvesting;
    private Hunger _hunger;
    private Handwork _handwork;
    private Camera _camera;
    private GameInterface _interface;
    private Point _screenSize;

    public SettlerGame()
    {
        var display = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;

        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = display.Width,
            PreferredBackBufferHeight = display.Height,
            IsFullScreen = true,

            // Keeps the resolution of the display, so switching to other programs is instant.
            HardwareModeSwitch = false
        };
        Content.RootDirectory = "Assets";

        // One update per displayed frame keeps the camera motion even.
        IsFixedTimeStep = false;
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _canvas = new Canvas(GraphicsDevice);
        _ground = new Ground(Content);
        _farmland = new Farmland(Content);
        _tallGrass = new TallGrass(Content);
        _forest = new Forest(Content);
        _hero = new Hero(Content, Vector2.Zero);
        _shadows = new Shadows(GraphicsDevice);
        _sunlight = new Sunlight(Content);
        _tileHighlight = new TileHighlight(GraphicsDevice);
        _camera = new Camera(_hero.Center);

        var backpack = CreateBackpack();

        _particles = new Particles(Content);
        _drops = new Drops(Content, backpack);
        _harvesting = new Harvesting(_forest, _particles, _drops);
        _hunger = new Hunger(_hero);
        _handwork = new Handwork(_hero, backpack, _hunger, _forest, _tallGrass, _farmland, _harvesting, _particles, _drops);
        _interface = new GameInterface(Content, _spriteBatch, _hero, backpack, _settings);

        FitToScreen();
    }

    protected override void Update(GameTime gameTime)
    {
        var elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;

        // The system can resize the window at any moment, for example to make room for the camera notch.
        if (GraphicsDevice.Viewport.Bounds.Size != _screenSize)
            FitToScreen();

        // With the backpack open the key only closes it.
        var isEscapePressed = !_interface.IsBackpackOpen && PhysicalKeyboard.IsKeyPressed(Key.Escape);

        if (isEscapePressed || GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed)
            Exit();

        _interface.Update(elapsed);
        IsMouseVisible = _interface.IsCursorVisible;

        Vector2? pointer = _interface.PointerOverWorld is { } position ? _camera.ToWorld(position) : null;

        // The hero goes first: the next blow starts in the same frame in which the last one ends.
        _hero.Update(elapsed, _forest);
        _handwork.Update(pointer, _interface.IsUsePressed, _interface.IsUseDown);
        _hunger.Update(elapsed);
        _harvesting.Update(elapsed);
        _drops.Update(elapsed, _hero);
        _particles.Update(elapsed);
        _forest.Update(elapsed, _hero);
        _tallGrass.Update(elapsed, _hero.Feet, _hero.Speed);
        _sunlight.Update(elapsed);
        _camera.Follow(_hero.Center, elapsed);

        _tileHighlight.Update(elapsed, _settings.IsTileHighlightOn && _handwork.NeedsTile ? pointer : null, _handwork.CanUseOn);
        _interface.UpdatePrompt(elapsed, _handwork.Gatherable?.Kind.Yield[0].Item, _camera.ToScreen(_hero.HeadTop));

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
        _farmland.Draw(_spriteBatch, visibleArea);
        _spriteBatch.End();

        _spriteBatch.Begin(SpriteSortMode.FrontToBack, samplerState: SamplerState.PointClamp, transformMatrix: transform);
        _tallGrass.Draw(_spriteBatch, visibleArea);
        _forest.Draw(_spriteBatch, visibleArea);
        _harvesting.Draw(_spriteBatch, visibleArea);
        _drops.Draw(_spriteBatch, visibleArea);
        _particles.Draw(_spriteBatch, visibleArea);
        _hero.Draw(_spriteBatch, visibleArea);
        _hero.DrawThroughLeaves(_spriteBatch, _forest.HeroCover);
        _spriteBatch.End();

        _spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: transform);
        _tileHighlight.Draw(_spriteBatch);
        _spriteBatch.End();

        _spriteBatch.Begin(transformMatrix: _canvas.Transform);
        _shadows.Draw(_spriteBatch);
        _spriteBatch.End();

        _canvas.End(_spriteBatch);

        _sunlight.Draw(_spriteBatch, visibleArea, _camera.Transform);

        _interface.Draw();

        base.Draw(gameTime);
    }

    private void FitToScreen()
    {
        _screenSize = GraphicsDevice.Viewport.Bounds.Size;

        _canvas.FitToScreen(_screenSize);
        _shadows.FitToScreen(_screenSize);
        _camera.FitToScreen(_screenSize);
        _interface.FitToScreen(_screenSize);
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
        var transform = _camera.Transform * _shadows.Transform;

        _shadows.Begin();

        _spriteBatch.Begin(
            samplerState: SamplerState.PointClamp,
            rasterizerState: RasterizerState.CullNone,
            transformMatrix: Shadows.Projection * transform);
        _forest.DrawShadows(_spriteBatch, visibleArea);
        _harvesting.DrawShadows(_spriteBatch);
        _drops.DrawShadows(_spriteBatch);
        _hero.DrawShadow(_spriteBatch);
        _spriteBatch.End();

        // The shade lies on the ground, not on the trees that stand over it.
        _spriteBatch.Begin(
            blendState: Shadows.Erase,
            samplerState: SamplerState.PointClamp,
            transformMatrix: transform);
        _forest.Draw(_spriteBatch, visibleArea);
        _harvesting.Draw(_spriteBatch, visibleArea);
        _spriteBatch.End();
    }
}
