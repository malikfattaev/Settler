using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Settler.Items;

namespace Settler.Interface;

/// <summary>Everything drawn over the world.</summary>
public class GameInterface
{
    // Screen pixels in a pixel of the interface.
    private const int Scale = 2;

    private readonly SpriteBatch _spriteBatch;
    private readonly Painter _painter;
    private readonly Pointer _pointer = new(Scale);
    private readonly Hud _hud;
    private readonly BackpackWindow _backpackWindow;

    public GameInterface(ContentManager content, SpriteBatch spriteBatch, Hero hero, Backpack backpack)
    {
        var screenSize = spriteBatch.GraphicsDevice.Viewport.Bounds.Size / new Point(Scale);

        _spriteBatch = spriteBatch;
        _painter = new Painter(content, spriteBatch);
        _hud = new Hud(screenSize, hero, backpack);
        _backpackWindow = new BackpackWindow(screenSize, _hud.Top, hero, backpack);
    }

    public bool IsBackpackOpen => _backpackWindow.IsOpen;

    public void Update(float elapsed, MouseState mouse)
    {
        _pointer.Update(mouse);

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
        var transform = Matrix.CreateTranslation(offset.X, offset.Y, 0f) * Matrix.CreateScale(Scale, Scale, 1f);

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
