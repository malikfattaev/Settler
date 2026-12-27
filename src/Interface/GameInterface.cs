using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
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

    // Screen pixels in a pixel of the interface. Always whole, so the picture stays sharp.
    private int _scale;
    private Hud _hud;
    private BackpackWindow _backpackWindow;

    public GameInterface(ContentManager content, SpriteBatch spriteBatch, Hero hero, Backpack backpack)
    {
        _spriteBatch = spriteBatch;
        _painter = new Painter(content, spriteBatch);
        _hero = hero;
        _backpack = backpack;
    }

    public bool IsBackpackOpen => _backpackWindow.IsOpen;

    /// <summary>Lays everything out for a screen of the given size.</summary>
    public void FitToScreen(Point screenSize)
    {
        var wasBackpackOpen = _backpackWindow is { IsOpen: true };

        _scale = Math.Max(1, (int)MathF.Round(screenSize.Y / BaseHeight));

        var size = screenSize / new Point(_scale);

        _hud = new Hud(size, _hero, _backpack);
        _backpackWindow = new BackpackWindow(size, _hero, _backpack);

        if (wasBackpackOpen)
            _backpackWindow.Open();
    }

    public void Update(float elapsed, MouseState mouse)
    {
        _pointer.Update(mouse, _scale);

        if (IsBackpackOpen && PhysicalKeyboard.IsKeyPressed(Key.Escape))
            _backpackWindow.Close();
        else if (PhysicalKeyboard.IsKeyPressed(Key.E) || _hud.IsBackpackButtonPressed(_pointer))
            ToggleBackpack();
        else if (!IsBackpackOpen)
            _hud.UpdateSelection(_pointer);

        _backpackWindow.Update(elapsed, _pointer);
        _hud.Update(elapsed);
    }

    public void Draw()
    {
        Begin(Vector2.Zero);
        _backpackWindow.DrawShade(_painter);
        _hud.Draw(_painter, _pointer, IsBackpackOpen);
        _spriteBatch.End();

        Begin(_backpackWindow.Slide);
        _backpackWindow.Draw(_painter, _pointer.Position);
        _spriteBatch.End();

        Begin(Vector2.Zero);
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
