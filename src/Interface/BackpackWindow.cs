using System;
using Microsoft.Xna.Framework;
using Settler.Items;

namespace Settler.Interface;

/// <summary>Crafting on the left and the backpack on the right.</summary>
public class BackpackWindow
{
    private const int Height = 262;
    private const int Gap = 6;

    // Seconds it takes to appear, and how far it slides on the way.
    private const float OpeningDuration = 0.16f;
    private const float SlideDistance = 14f;

    private const float ShadeOpacity = 0.3f;

    private readonly Rectangle _screen;
    private readonly Backpack _backpack;
    private readonly CraftingPanel _craftingPanel;
    private readonly BackpackPanel _backpackPanel;

    // From 0 when closed to 1 when fully open.
    private float _openness;

    /// <param name="bottom">Lower edge of the space the window can take.</param>
    public BackpackWindow(Point screenSize, int bottom, Hero hero, Backpack backpack)
    {
        const int width = CraftingPanel.Width + Gap + BackpackPanel.Width;
        var corner = new Point((screenSize.X - width) / 2, (bottom - Height) / 2);

        _screen = new Rectangle(Point.Zero, screenSize);
        _backpack = backpack;
        _craftingPanel = new CraftingPanel(new Rectangle(corner, new Point(CraftingPanel.Width, Height)), backpack);
        _backpackPanel = new BackpackPanel(
            new Rectangle(corner.X + CraftingPanel.Width + Gap, corner.Y, BackpackPanel.Width, Height), hero, backpack);
    }

    public bool IsOpen { get; private set; }

    /// <summary>How far the window has slid from its place.</summary>
    public Vector2 Slide => new(0f, (1f - Ease(_openness)) * SlideDistance);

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

        if (!IsOpen)
            return;

        _craftingPanel.Update(elapsed, pointer);
        _backpackPanel.Update(pointer);
    }

    public void DrawShade(Painter painter)
    {
        painter.DrawFill(_screen, Palette.Ink * (ShadeOpacity * Ease(_openness)));
    }

    public void Draw(Painter painter, Point pointer)
    {
        if (_openness == 0f)
            return;

        painter.Opacity = Ease(_openness);
        _craftingPanel.Draw(painter, pointer);
        _backpackPanel.Draw(painter, pointer);
        painter.Opacity = 1f;
    }

    /// <summary>Draws what follows the pointer: the held stack or the name of the item under it.</summary>
    public void DrawAtPointer(Painter painter, Point pointer)
    {
        if (!IsOpen)
            return;

        if (_backpack.Held is { } held)
            painter.DrawStack(held, pointer - new Point(SlotGrid.SlotSize / 2));
        else if (_backpackPanel.GetItemAt(pointer) is { } item)
            DrawName(painter, item.Name, pointer);
    }

    private static float Ease(float progress)
    {
        return MathHelper.SmoothStep(0f, 1f, progress);
    }

    private void DrawName(Painter painter, string name, Point pointer)
    {
        var size = new Point(painter.Measure(name) + 14, painter.LineHeight + 9);
        var corner = pointer + new Point(8, -size.Y);

        corner.X = Math.Min(corner.X, _screen.Right - size.X);
        painter.DrawPlaque(new Rectangle(corner, size));
        painter.DrawText(name, corner + new Point(7, 4), Palette.Ink);
    }
}
