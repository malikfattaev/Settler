using Microsoft.Xna.Framework;
using Settler.Items;

namespace Settler.Interface;

/// <summary>The hero with their condition, and all the slots of the backpack.</summary>
public class BackpackPanel
{
    public const int Width = SlotGrid.Width + Padding * 2;

    private const int Padding = 14;
    private const int TitleTop = 9;
    private const int HeroTop = 24;
    private const int StorageTop = 98;
    private const int QuickLabelTop = 212;
    private const int QuickTop = 225;

    private static readonly Point HeroFrameSize = new(50, 66);
    private static readonly Point HeroFeet = new(25, 58);

    private readonly Rectangle _area;
    private readonly Hero _hero;
    private readonly Backpack _backpack;
    private readonly SlotGrid _storage;
    private readonly SlotGrid _quickSlots;

    public BackpackPanel(Rectangle area, Hero hero, Backpack backpack)
    {
        _area = area;
        _hero = hero;
        _backpack = backpack;
        _storage = new SlotGrid(area.Location + new Point(Padding, StorageTop), Backpack.QuickSlotCount, Backpack.StorageSlotCount);
        _quickSlots = new SlotGrid(area.Location + new Point(Padding, QuickTop), 0, Backpack.QuickSlotCount);
    }

    public void Update(Pointer pointer)
    {
        if (GetSlotAt(pointer.Position) is not { } slot)
            return;

        if (pointer.IsRightPressed)
            _backpack.SplitHeld(slot);
        else if (pointer.IsLeftPressed && _backpack.Held is null && IsShiftDown())
            _backpack.MoveAcross(slot);
        else if (pointer.IsLeftPressed)
            _backpack.MoveHeld(slot);
    }

    public void Draw(Painter painter, Point pointer)
    {
        painter.DrawPanel(_area);
        painter.DrawCentredText("Рюкзак", new Point(_area.Center.X, _area.Top + TitleTop), Palette.Ink);

        DrawHero(painter);

        _storage.Draw(painter, _backpack, pointer);
        painter.DrawText("Быстрые слоты", _area.Location + new Point(Padding, QuickLabelTop), Palette.Muted);
        _quickSlots.Draw(painter, _backpack, pointer);
    }

    /// <summary>Item under the pointer.</summary>
    public Item GetItemAt(Point pointer)
    {
        return GetSlotAt(pointer) is { } slot ? _backpack[slot]?.Item : null;
    }

    private static bool IsShiftDown()
    {
        return PhysicalKeyboard.IsKeyDown(Key.LeftShift) || PhysicalKeyboard.IsKeyDown(Key.RightShift);
    }

    private int? GetSlotAt(Point point)
    {
        return _storage.GetSlotAt(point) ?? _quickSlots.GetSlotAt(point);
    }

    private void DrawHero(Painter painter)
    {
        var frame = new Rectangle(_area.Location + new Point(Padding, HeroTop), HeroFrameSize);
        var meadow = frame;
        meadow.Inflate(-4, -4);

        painter.DrawPlaque(frame);
        painter.DrawFill(meadow, Palette.Meadow);
        _hero.DrawPortrait(painter.SpriteBatch, (frame.Location + HeroFeet).ToVector2(), Color.White * painter.Opacity);

        var left = frame.Right + 8;
        var width = _area.Right - Padding - left;

        DrawVital(painter, new Point(left, frame.Top + 1), width, "Здоровье", _hero.Health, Palette.Health);
        DrawVital(painter, new Point(left, frame.Top + 26), width, "Сытость", _hero.Food, Palette.Food);

        painter.DrawText("В руках:", new Point(left, frame.Top + 52), Palette.Muted);
        painter.DrawText(_backpack.Selected?.Item.Name ?? "пусто", new Point(left + painter.Measure("В руках: "), frame.Top + 52), Palette.Ink);
    }

    private static void DrawVital(Painter painter, Point position, int width, string name, Vital vital, Color color)
    {
        var value = $"{vital.Value}/{vital.Max}";

        painter.DrawText(name, position, Palette.Ink);
        painter.DrawText(value, position + new Point(width - painter.Measure(value), 0), Palette.Ink);
        painter.DrawBar(position + new Point(0, 11), width, vital.Share, color);
    }
}
