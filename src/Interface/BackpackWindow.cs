using System;
using Microsoft.Xna.Framework;
using Settler.Items;

namespace Settler.Interface;

/// <summary>Crafting on the left, the backpack on the right and buttons with settings at its side.</summary>
public class BackpackWindow
{
    private const int Height = 254;
    private const int Gap = 6;

    // Seconds it takes to appear, and how far it slides on the way.
    private const float OpeningDuration = 0.2f;
    private const float SlideDistance = 14f;

    private const float ShadeOpacity = 0.3f;

    private readonly Rectangle _screen;
    private readonly Backpack _backpack;
    private readonly CraftingPanel _craftingPanel;
    private readonly BackpackPanel _backpackPanel;
    private readonly TogglePanel _togglePanel;
    private readonly ItemCard _card = new();

    // From 0 when closed to 1 when fully open.
    private float _openness;

    public BackpackWindow(Point screenSize, Hero hero, Backpack backpack, GameSettings settings)
    {
        const int width = CraftingPanel.Width + Gap + BackpackPanel.Width;
        var corner = new Point((screenSize.X - width) / 2, (screenSize.Y - Height) / 2);

        _screen = new Rectangle(Point.Zero, screenSize);
        _backpack = backpack;
        _craftingPanel = new CraftingPanel(new Rectangle(corner, new Point(CraftingPanel.Width, Height)), backpack);
        _backpackPanel = new BackpackPanel(
            new Rectangle(corner.X + CraftingPanel.Width + Gap, corner.Y, BackpackPanel.Width, Height), hero, backpack);
        _togglePanel = new TogglePanel(new Point(corner.X + width + Gap, corner.Y), settings);
    }

    public bool IsOpen { get; private set; }

    /// <summary>How visible the window is, from 0 when closed to 1 when fully open.</summary>
    public float Visibility => MathHelper.SmoothStep(0f, 1f, _openness);

    /// <summary>How far the window has slid from its place.</summary>
    public Vector2 Slide => new(0f, (1f - Visibility) * SlideDistance);

    public void Open()
    {
        IsOpen = true;
    }

    /// <summary>Closes the window unless the item in the hand has nowhere to go.</summary>
    public void Close()
    {
        IsOpen = !_backpack.TryReturnHeld();
    }

    public void Update(float elapsed, Pointer pointer)
    {
        var change = elapsed / OpeningDuration;
        _openness = Math.Clamp(_openness + (IsOpen ? change : -change), 0f, 1f);
        _togglePanel.UpdateKeys();
        _backpackPanel.UpdateVitals(elapsed);
        _card.Update(elapsed, IsOpen && _backpack.Held is null ? GetItemAt(pointer.Position) : null);

        if (!IsOpen)
            return;

        _craftingPanel.Update(elapsed, pointer);
        _backpackPanel.Update(elapsed, pointer);
        _togglePanel.Update(elapsed, pointer);
    }

    public void DrawShade(Painter painter)
    {
        painter.DrawFill(_screen, Palette.Ink * (ShadeOpacity * Visibility));
    }

    public void Draw(Painter painter)
    {
        if (_openness == 0f)
            return;

        painter.Opacity = Visibility;
        _craftingPanel.Draw(painter);
        _backpackPanel.Draw(painter);
        _togglePanel.Draw(painter);
        painter.Opacity = 1f;
    }

    /// <summary>Draws what follows the pointer: the held stack, or a card or a hint about what is under it.</summary>
    public void DrawAtPointer(Painter painter, Point pointer)
    {
        _card.Draw(painter, pointer, _screen);

        if (!IsOpen)
            return;

        if (_backpack.Held is { } held)
            painter.DrawStack(held, pointer - new Point(SlotGrid.SlotSize / 2));
        else if ((_craftingPanel.GetHintAt(pointer) ?? _togglePanel.GetHintAt(pointer)) is { } hint)
            DrawHint(painter, hint, pointer);
    }

    private Item GetItemAt(Point pointer)
    {
        return _backpackPanel.GetItemAt(pointer) ?? _craftingPanel.GetItemAt(pointer);
    }

    private void DrawHint(Painter painter, string hint, Point pointer)
    {
        var size = new Point(painter.Measure(hint) + 14, painter.LineHeight + 9);
        var corner = pointer + new Point(8, -size.Y);

        corner.X = Math.Min(corner.X, _screen.Right - size.X);
        painter.DrawPlaque(new Rectangle(corner, size));
        painter.DrawText(hint, corner + new Point(7, 4), Palette.Ink);
    }
}
