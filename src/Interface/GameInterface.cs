using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Settler.Items;

namespace Settler.Interface;

/// <summary>Everything drawn over the world.</summary>
public class GameInterface
{
    // Height of the screen that gives the interface its natural size.
    private const float BaseHeight = 480f;

    private readonly SpriteBatch _spriteBatch;
    private readonly Painter _painter;
    private readonly Pointer _pointer = new();
    private readonly Hero _hero;
    private readonly Backpack _backpack;
    private readonly GameSettings _settings;
    private readonly DayCycle _dayCycle;
    private readonly GameCursor _cursor;
    private readonly DeathScreen _deathScreen;
    private readonly Prompt _prompt = new();

    // In pixels of the interface.
    private Point _size;

    // Screen pixels in a pixel of the interface. Always whole, so the picture stays sharp.
    private int _scale;
    private Hud _hud;
    private ClockPanel _clock;
    private BackpackWindow _backpackWindow;

    // Whether the button was pressed over the world, not over a slot that the pointer has left since then.
    private bool _isHoldingWorld;

    public GameInterface(ContentManager content, SpriteBatch spriteBatch, Hero hero, Backpack backpack, GameSettings settings, DayCycle dayCycle, Revival revival)
    {
        _spriteBatch = spriteBatch;
        _painter = new Painter(content, spriteBatch);
        _hero = hero;
        _backpack = backpack;
        _settings = settings;
        _dayCycle = dayCycle;
        _deathScreen = new DeathScreen(revival);
        _cursor = new GameCursor(content.Load<Texture2D>("Interface/Cursor"));
    }

    public bool IsBackpackOpen => _backpackWindow.IsOpen;

    /// <summary>Where the pointer is on the screen, or nothing if the interface is under it.</summary>
    public Point? PointerOverWorld => IsBackpackOpen || _hud.Contains(_pointer.Position) || _clock.Contains(_pointer.Position) ? null : _pointer.ScreenPosition;

    /// <summary>Whether the button that uses the item in the hands has just gone down over the world.</summary>
    public bool IsUsePressed => _pointer.IsLeftPressed && PointerOverWorld is not null;

    public bool IsUseDown => _isHoldingWorld && PointerOverWorld is not null;

    /// <summary>Whether the button that touches things whatever is in the hands has just gone down over the world.</summary>
    public bool IsTouchPressed => _pointer.IsRightPressed && PointerOverWorld is not null;

    /// <summary>The open backpack always shows the cursor, its slots and buttons are for the mouse.</summary>
    public bool IsCursorVisible => _settings.IsCursorOn || IsBackpackOpen;

    /// <summary>Lays everything out for a screen of the given size.</summary>
    public void FitToScreen(Point screenSize)
    {
        var wasBackpackOpen = _backpackWindow is { IsOpen: true };

        _scale = Math.Max(1, (int)MathF.Round(screenSize.Y / BaseHeight));

        _painter.Scale = _scale;

        _size = screenSize / new Point(_scale);

        _hud = new Hud(_size, _hero, _backpack);
        _clock = new ClockPanel(new Point(Hud.Margin), _dayCycle);
        _backpackWindow = new BackpackWindow(_size, _hero, _backpack, _settings);
        _cursor.FitToScreen(_scale);

        if (wasBackpackOpen)
            _backpackWindow.Open();
    }

    public void Update(float elapsed)
    {
        _pointer.Update(_scale);

        if (IsBackpackOpen && (_hero.IsDead || PhysicalKeyboard.IsKeyPressed(Key.Escape)))
            _backpackWindow.Close();
        else if (!_hero.IsDead && (PhysicalKeyboard.IsKeyPressed(Key.E) || _hud.IsBackpackButtonPressed(_pointer)))
            ToggleBackpack();
        else if (!IsBackpackOpen)
            _hud.UpdateSelection(_pointer);

        _backpackWindow.Update(elapsed, _pointer);
        _hud.Update(elapsed, _pointer.Position);
        _clock.Update(elapsed);
        _isHoldingWorld = IsUsePressed || _isHoldingWorld && _pointer.IsLeftDown && !IsBackpackOpen;
    }

    /// <summary>Shows what the hero can pick.</summary>
    /// <param name="item">What it is, or nothing.</param>
    /// <param name="screenPosition">Point of the screen over the hero.</param>
    public void UpdatePrompt(float elapsed, Item item, Vector2 screenPosition)
    {
        _prompt.Update(elapsed, item, screenPosition / _scale);
    }

    public void Draw()
    {
        Begin(_painter.Snap(_prompt.Anchor));
        _prompt.Draw(_painter);
        _spriteBatch.End();

        Begin(Vector2.Zero);
        _backpackWindow.DrawShade(_painter);
        _hud.Draw(_painter, _backpackWindow.Visibility);
        _clock.Draw(_painter);
        _spriteBatch.End();

        Begin(_painter.Snap(_backpackWindow.Slide));
        _backpackWindow.Draw(_painter);
        _spriteBatch.End();

        Begin(_pointer.Remainder);
        _backpackWindow.DrawAtPointer(_painter, _pointer.Position);
        _spriteBatch.End();

        Begin(Vector2.Zero);
        _deathScreen.DrawDarkness(_painter, _size);
        _spriteBatch.End();

        Begin(Vector2.Zero, DeathScreen.TextScale);
        _deathScreen.DrawText(_painter, _size);
        _spriteBatch.End();
    }

    /// <param name="zoom">How much larger than usual everything is.</param>
    private void Begin(Vector2 offset, int zoom = 1)
    {
        var transform = Matrix.CreateTranslation(offset.X, offset.Y, 0f) * Matrix.CreateScale(_scale * zoom, _scale * zoom, 1f);

        _spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: transform);
    }

    private void ToggleBackpack()
    {
        if (IsBackpackOpen)
            _backpackWindow.Close();
        else
            _backpackWindow.Open();
    }
}
