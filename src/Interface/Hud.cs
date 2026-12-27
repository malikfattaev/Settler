using System;
using Microsoft.Xna.Framework;
using Settler.Items;

namespace Settler.Interface;

/// <summary>The bottom of the screen: health and food, quick slots and buttons.</summary>
public class Hud
{
    private const int Margin = 4;
    private const int PanelPadding = 7;
    private const int ButtonSize = 32;
    private const int ButtonGap = 4;

    // Height of the shaded lower edge. Pictures are centred on the face above it.
    private const int ButtonThickness = 2;

    private const int VitalHeight = 16;
    private const int VitalBarWidth = 84;
    private const int VitalBarGap = 3;

    // The name of a newly selected item stays for a while and fades. In seconds.
    private const float NameDuration = 1.6f;
    private const float NameFadeDuration = 0.4f;

    private readonly Hero _hero;
    private readonly Backpack _backpack;
    private readonly Rectangle _quickPanel;
    private readonly SlotGrid _quickSlots;
    private readonly Rectangle _backpackButton;
    private readonly Rectangle _bookButton;

    private Item _namedItem;
    private float _nameTimeLeft;

    public Hud(Point screenSize, Hero hero, Backpack backpack)
    {
        _hero = hero;
        _backpack = backpack;

        var panelSize = new Point(SlotGrid.Width, SlotGrid.SlotSize) + new Point(PanelPadding * 2);
        var bottom = screenSize.Y - Margin;

        _quickPanel = new Rectangle(new Point((screenSize.X - panelSize.X) / 2, bottom - panelSize.Y), panelSize);
        _quickSlots = new SlotGrid(_quickPanel.Location + new Point(PanelPadding), 0, Backpack.QuickSlotCount);
        _bookButton = new Rectangle(screenSize.X - Margin - ButtonSize, bottom - ButtonSize, ButtonSize, ButtonSize);
        _backpackButton = _bookButton with { X = _bookButton.X - ButtonGap - ButtonSize };
        _namedItem = backpack.Selected?.Item;
    }

    public bool IsBackpackButtonPressed(Pointer pointer)
    {
        return pointer.IsLeftPressed && _backpackButton.Contains(pointer.Position);
    }

    /// <summary>Selects quick slots with number keys, the wheel and clicks.</summary>
    public void UpdateSelection(Pointer pointer)
    {
        for (var slot = 0; slot < Backpack.QuickSlotCount; slot++)
        {
            if (PhysicalKeyboard.IsKeyPressed(Key.Digit1 + slot))
                _backpack.SelectedQuickSlot = slot;
        }

        _backpack.SelectedQuickSlot += pointer.WheelSteps;

        if (pointer.IsLeftPressed && _quickSlots.GetSlotAt(pointer.Position) is { } clicked)
            _backpack.SelectedQuickSlot = clicked;
    }

    public void Update(float elapsed)
    {
        _nameTimeLeft = MathF.Max(0f, _nameTimeLeft - elapsed);

        var item = _backpack.Selected?.Item;

        if (item == _namedItem)
            return;

        _namedItem = item;
        _nameTimeLeft = NameDuration;
    }

    public void Draw(Painter painter, Pointer pointer, bool isBackpackOpen)
    {
        DrawVital(painter, 1, Icon.Heart, _hero.Health, Palette.Health);
        DrawVital(painter, 0, Icon.Food, _hero.Food, Palette.Food);

        DrawButton(painter, pointer, _backpackButton, Icon.Backpack, isBackpackOpen);
        DrawButton(painter, pointer, _bookButton, Icon.Book, false);

        // The open backpack shows the quick slots itself.
        if (isBackpackOpen)
            return;

        painter.DrawPanel(_quickPanel);
        _quickSlots.Draw(painter, _backpack, pointer.Position);
        DrawItemName(painter);
    }

    private static void DrawButton(Painter painter, Pointer pointer, Rectangle area, Icon icon, bool isActive)
    {
        var look = isActive ? ButtonLook.Active : area.Contains(pointer.Position) ? ButtonLook.Hovered : ButtonLook.Normal;

        painter.DrawButton(area, look);
        painter.DrawIcon(icon, area.Location + new Point((ButtonSize - Painter.IconSize) / 2) - new Point(0, ButtonThickness / 2));
    }

    /// <param name="row">Counted from the bottom of the screen.</param>
    private void DrawVital(Painter painter, int row, Icon icon, Vital vital, Color color)
    {
        var top = _quickPanel.Bottom - (row + 1) * VitalHeight;

        painter.DrawIcon(icon, new Point(Margin, top + (VitalHeight - Painter.IconSize) / 2));
        painter.DrawBar(new Point(Margin + Painter.IconSize + VitalBarGap, top + (VitalHeight - Painter.BarHeight) / 2), VitalBarWidth, vital.Share, color);
    }

    private void DrawItemName(Painter painter)
    {
        if (_namedItem is null || _nameTimeLeft == 0f)
            return;

        var position = new Point(_quickPanel.Center.X - painter.Measure(_namedItem.Name) / 2, _quickPanel.Top - painter.LineHeight - 4);

        painter.DrawOutlinedText(_namedItem.Name, position, Palette.Light, MathF.Min(1f, _nameTimeLeft / NameFadeDuration));
    }
}
