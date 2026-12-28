using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Settler.Interface;
using Settler.Items;

namespace Settler;

public class SettlerGame : Game
{
    // Share of the light of a fire that is seen in broad daylight.
    private const float DayFireLight = 0.12f;

    // A longer frame would carry bodies through walls. In seconds.
    private const float MaxFrameDuration = 0.05f;

    private readonly GameSettings _settings = new();

    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private Canvas _canvas;
    private Ground _ground;
    private Farmland _farmland;
    private TallGrass _tallGrass;
    private Forest _forest;
    private Structures _structures;
    private Obstacles _obstacles;
    private Combat _combat;
    private Zombies _zombies;
    private Revival _revival;
    private Hero _hero;
    private Shadows _shadows;
    private DayCycle _dayCycle;
    private Lighting _lighting;
    private TileHighlight _tileHighlight;
    private Blueprint _blueprint;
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
        _dayCycle = new DayCycle();
        _lighting = new Lighting(GraphicsDevice, Content);
        _tileHighlight = new TileHighlight(GraphicsDevice);
        _blueprint = new Blueprint(GraphicsDevice);
        _camera = new Camera(_hero.Center);

        var backpack = CreateBackpack();

        _particles = new Particles(Content);
        _structures = new Structures(Content, _particles);
        _obstacles = new Obstacles(_forest, _structures);
        _combat = new Combat(_obstacles);
        _zombies = new Zombies(Content, _hero, _structures, _obstacles, _combat, _particles);
        _revival = new Revival(_hero, _structures, _obstacles, _zombies, _camera);
        _drops = new Drops(Content, backpack);
        _harvesting = new Harvesting(_forest, _structures, _particles, _drops);
        _hunger = new Hunger(_hero);
        _handwork = new Handwork(_hero, backpack, _hunger, _forest, _tallGrass, _farmland, _structures, _combat, _harvesting, _particles, _drops);
        _interface = new GameInterface(Content, _spriteBatch, _hero, backpack, _settings, _dayCycle, _revival);

        FitToScreen();
    }

    protected override void Update(GameTime gameTime)
    {
        var elapsed = MathF.Min((float)gameTime.ElapsedGameTime.TotalSeconds, MaxFrameDuration);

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
        _hero.Update(elapsed, _obstacles);
        _handwork.Update(pointer, _interface.IsUsePressed, _interface.IsUseDown, _interface.IsTouchPressed);
        _hunger.Update(elapsed);
        _harvesting.Update(elapsed);
        _drops.Update(elapsed, _hero);
        _zombies.Update(elapsed, Sky.GetDarkness(_dayCycle.Hour), _camera.VisibleArea);
        _revival.Update(elapsed);
        _particles.Update(elapsed);
        _structures.Update(elapsed);

        Walker[] walkers = [_hero.Walker, .. _zombies.Walkers];

        _forest.Update(elapsed, walkers, [_hero.Silhouette, .. _zombies.Threats]);
        _tallGrass.Update(elapsed, walkers);
        _dayCycle.Update(elapsed);
        _lighting.Update(elapsed);
        _camera.Follow(_hero.Center, elapsed);

        _blueprint.Update(elapsed, _handwork.Plan, _handwork.TileTarget is { IsPossible: true });
        _tileHighlight.Update(elapsed, _settings.IsTileHighlightOn ? _handwork.TileTarget : null);
        _interface.UpdatePrompt(elapsed, _handwork.Gatherable?.Kind.Pickings[0].Item, _camera.ToScreen(_hero.HeadTop));

        PhysicalKeyboard.EndFrame();

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        var visibleArea = _camera.VisibleArea;
        var transform = _camera.Transform * _canvas.Transform;

        DrawShadows(visibleArea);
        _lighting.Collect(_spriteBatch, visibleArea, _camera.Transform, Sky.GetLight(_dayCycle.Hour), GetLights());

        _blueprint.Collect(_spriteBatch);

        _canvas.Begin();

        _spriteBatch.Begin(samplerState: SamplerState.PointWrap, transformMatrix: transform);
        _ground.Draw(_spriteBatch, visibleArea);
        _farmland.Draw(_spriteBatch, visibleArea);
        _spriteBatch.End();

        _spriteBatch.Begin(SpriteSortMode.FrontToBack, samplerState: SamplerState.PointClamp, transformMatrix: transform);
        _tallGrass.Draw(_spriteBatch, visibleArea);
        _forest.Draw(_spriteBatch, visibleArea);
        _structures.Draw(_spriteBatch, visibleArea);
        _blueprint.Draw(_spriteBatch, visibleArea);
        _harvesting.Draw(_spriteBatch, visibleArea);
        _drops.Draw(_spriteBatch, visibleArea);
        _particles.Draw(_spriteBatch, visibleArea);
        _zombies.Draw(_spriteBatch, visibleArea);
        _zombies.DrawThroughLeaves(_spriteBatch, _forest);
        _hero.Draw(_spriteBatch, visibleArea);
        _hero.DrawThroughLeaves(_spriteBatch, _forest.GetCover(_hero.Silhouette));
        _spriteBatch.End();

        _spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: transform);
        _tileHighlight.Draw(_spriteBatch);
        _spriteBatch.End();

        _spriteBatch.Begin(transformMatrix: _canvas.Transform);
        _shadows.Draw(_spriteBatch);
        _spriteBatch.End();

        _canvas.End(_spriteBatch);

        _lighting.Draw(_spriteBatch);

        _interface.Draw();

        base.Draw(gameTime);
    }

    private void FitToScreen()
    {
        _screenSize = GraphicsDevice.Viewport.Bounds.Size;

        _canvas.FitToScreen(_screenSize);
        _shadows.FitToScreen(_screenSize);
        _lighting.FitToScreen(_screenSize);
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

    /// <summary>Fires are bright at night and hardly seen in the sun.</summary>
    private IEnumerable<Light> GetLights()
    {
        var darkness = Sky.GetDarkness(_dayCycle.Hour);

        return _structures.Lights.Select(light => light with { Color = light.Color * MathHelper.Lerp(DayFireLight, 1f, darkness) });
    }

    private void DrawShadows(Rectangle visibleArea)
    {
        var transform = _camera.Transform * _shadows.Transform;
        var (lean, strength) = Sky.GetShadow(_dayCycle.Hour);

        _shadows.Update(lean, strength);
        _shadows.Begin();

        _spriteBatch.Begin(
            samplerState: SamplerState.PointClamp,
            rasterizerState: RasterizerState.CullNone,
            transformMatrix: _shadows.Projection * transform);
        _forest.DrawShadows(_spriteBatch, visibleArea, _shadows);
        _structures.DrawShadows(_spriteBatch, visibleArea, _shadows);
        _harvesting.DrawShadows(_spriteBatch, _shadows);
        _drops.DrawShadows(_spriteBatch, _shadows);
        _zombies.DrawShadows(_spriteBatch, _shadows);
        _hero.DrawShadow(_spriteBatch, _shadows);
        _spriteBatch.End();

        // The shade lies on the ground, not on the trees that stand over it.
        _spriteBatch.Begin(
            blendState: Shadows.Erase,
            samplerState: SamplerState.PointClamp,
            transformMatrix: transform);
        _forest.Draw(_spriteBatch, visibleArea);
        _structures.Draw(_spriteBatch, visibleArea);
        _harvesting.Draw(_spriteBatch, visibleArea);
        _spriteBatch.End();
    }
}
