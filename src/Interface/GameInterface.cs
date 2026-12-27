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
    private readonly GameCursor _cursor;

    // Screen pixels in a pixel of the interface. Always whole, so the picture stays sharp.
    private int _scale;
    private Hud _hud;
    private BackpackWindow _backpackWindow;

    public GameInterface(ContentManager content, SpriteBatch spriteBatch, Hero hero, Backpack backpack, GameSettings settings)
    {
        _spriteBatch = spriteBatch;
        _painter = new Painter(content, spriteBatch);
        _hero = hero;
        _backpack = backpack;
        _settings = settings;
        _cursor = new GameCursor(content.Load<Texture2D>("Interface/Cursor"));
    }

    public bool IsBackpackOpen => _backpackWindow.IsOpen;

    /// <summary>Where the pointer is on the screen, or nothing if the interface is under it.</summary>
    public Point? PointerOverWorld => IsBackpackOpen || _hud.Contains(_pointer.Position) ? null : _pointer.ScreenPosition;

    /// <summary>Over the interface the cursor is always there, otherwise its buttons would be hard to hit.</summary>
    public bool IsCursorVisible => _settings.IsWorldCursorOn || PointerOverWorld is null;

    /// <summary>Lays everything out for a screen of the given size.</summary>
    public void FitToScreen(Point screenSize)
    {
        var wasBackpackOpen = _backpackWindow is { IsOpen: true };

        _scale = Math.Max(1, (int)MathF.Round(screenSize.Y / BaseHeight));

        _painter.Scale = _scale;

        var size = screenSize / new Point(_scale);

        _hud = new Hud(size, _hero, _backpack);
        _backpackWindow = new BackpackWindow(size, _hero, _backpack, _settings);
        _cursor.FitToScreen(_scale);

        if (wasBackpackOpen)
            _backpackWindow.Open();
    }

    public void Update(float elapsed)
    {
        _pointer.Update(_scale);

        if (IsBackpackOpen && PhysicalKeyboard.IsKeyPressed(Key.Escape))
            _backpackWindow.Close();
        else if (PhysicalKeyboard.IsKeyPressed(Key.E) || _hud.IsBackpackButtonPressed(_pointer))
            ToggleBackpack();
        else if (!IsBackpackOpen)
            _hud.UpdateSelection(_pointer);

        _backpackWindow.Update(elapsed, _pointer);
        _hud.Update(elapsed, _pointer.Position);
    }

    public void Draw()
    {
        Begin(Vector2.Zero);
        _backpackWindow.DrawShade(_painter);
        _hud.Draw(_painter, _backpackWindow.Visibility);
        _spriteBatch.End();

        Begin(_painter.Snap(_backpackWindow.Slide));
        _backpackWindow.Draw(_painter);
        _spriteBatch.End();

        Begin(_pointer.Remainder);
        _backpackWindow.DrawAtPointer(_painter, _pointer.Position);
        _spriteBatch.End();
    }

    private void Begin(Vector2 offset)
    {
        var transform = Matrix.CreateTranslation(offset.X, offset.Y, 0f) * Matrix.CreateScale(_scale, _scale, 1f);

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
