using System;
using Microsoft.Xna.Framework;
using Settler.Items;

namespace Settler.Interface;

/// <summary>The bottom of the screen: health and food, quick slots and buttons.</summary>
public class Hud
{
    private const int Margin = 4;
    private const int PanelPadding = 7;

    // Block with health and food, as tall as the panel with the quick slots.
    private const int VitalsWidth = 134;
    private const int VitalsPadding = 5;
    private const int VitalHeight = 15;
    private const int VitalBarLeft = 26;
    private const int VitalBarWidth = 78;
    private const int VitalValueLeft = 109;

    // How fast the selection frame catches up with the selected slot.
    private const float SelectionSpeed = 24f;

    // The name of a newly selected item stays for a while and fades. In seconds.
    private const float NameDuration = 1.6f;
    private const float NameFadeDuration = 0.4f;

    private readonly Hero _hero;
    private readonly Backpack _backpack;
    private readonly Rectangle _quickPanel;
    private readonly SlotGrid _quickSlots;
    private readonly Rectangle _buttonPanel;
    private readonly Rectangle _backpackButton;
    private readonly Rectangle _bookButton;
    private readonly Rectangle _vitalsPanel;
    private readonly Glow _buttonGlow = new(2);

    private Item _namedItem;
    private float _nameTimeLeft;

    // Between two slots while the frame is on its way.
    private float _selection;

    public Hud(Point screenSize, Hero hero, Backpack backpack)
    {
        _hero = hero;
        _backpack = backpack;

        var panelSize = new Point(SlotGrid.Width, SlotGrid.SlotSize) + new Point(PanelPadding * 2);
        var bottom = screenSize.Y - Margin;

        _quickPanel = new Rectangle(new Point((screenSize.X - panelSize.X) / 2, bottom - panelSize.Y), panelSize);
        _quickSlots = new SlotGrid(_quickPanel.Location + new Point(PanelPadding), 0, Backpack.QuickSlotCount);

        var buttonPanelWidth = SlotGrid.SlotSize * 2 + SlotGrid.Gap + PanelPadding * 2;

        _buttonPanel = _quickPanel with { X = screenSize.X - Margin - buttonPanelWidth, Width = buttonPanelWidth };
        _backpackButton = new Rectangle(_buttonPanel.Location + new Point(PanelPadding), new Point(SlotGrid.SlotSize));
        _bookButton = _backpackButton with { X = _backpackButton.Right + SlotGrid.Gap };
        _vitalsPanel = new Rectangle(Margin, _quickPanel.Y, VitalsWidth, _quickPanel.Height);
        _namedItem = backpack.Selected?.Item;
        _selection = backpack.SelectedQuickSlot;
    }

    public bool Contains(Point point)
    {
        return _vitalsPanel.Contains(point) || _quickPanel.Contains(point) || _buttonPanel.Contains(point);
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

        // One slot at a time, however hard the wheel is spun.
        _backpack.SelectedQuickSlot += Math.Sign(pointer.WheelSteps);

        if (pointer.IsLeftPressed && _quickSlots.GetSlotAt(pointer.Position) is { } clicked)
            _backpack.SelectedQuickSlot = clicked;
    }

    public void Update(float elapsed, Point pointer)
    {
        _quickSlots.Update(elapsed, pointer);
        _buttonGlow.Update(elapsed, _backpackButton.Contains(pointer) ? 0 : _bookButton.Contains(pointer) ? 1 : null);
        _selection = MathHelper.Lerp(_backpack.SelectedQuickSlot, _selection, MathF.Exp(-SelectionSpeed * elapsed));
        _nameTimeLeft = MathF.Max(0f, _nameTimeLeft - elapsed);

        var item = _backpack.Selected?.Item;

        if (item == _namedItem)
            return;

        _namedItem = item;
        _nameTimeLeft = NameDuration;
    }

    /// <param name="backpackVisibility">How far the backpack has opened, from 0 to 1.</param>
    public void Draw(Painter painter, float backpackVisibility)
    {
        painter.DrawPanel(_vitalsPanel);
        DrawVital(painter, 0, Icon.Heart, _hero.Health, Palette.Health);
        DrawVital(painter, 1, Icon.Food, _hero.Food, Palette.Food);

        painter.DrawPanel(_buttonPanel);
        DrawButton(painter, _backpackButton, Icon.Backpack, _buttonGlow[0], backpackVisibility);
        DrawButton(painter, _bookButton, Icon.Book, _buttonGlow[1], 0f);

        // The open backpack shows the quick slots itself.
        painter.Opacity = 1f - backpackVisibility;
        painter.DrawPanel(_quickPanel);
        _quickSlots.Draw(painter, _backpack, _selection);
        DrawItemName(painter);
        painter.Opacity = 1f;
    }

    /// <param name="activity">How far the button has turned into an active one, from 0 to 1.</param>
    private static void DrawButton(Painter painter, Rectangle area, Icon icon, float glow, float activity)
    {
        painter.DrawSlot(area.Location, glow);
        painter.DrawSelection(area.Location.ToVector2(), activity);
        painter.DrawIcon(icon, area.Location + new Point((SlotGrid.SlotSize - Painter.IconSize) / 2));
    }

    private void DrawVital(Painter painter, int row, Icon icon, Vital vital, Color color)
    {
        var corner = _vitalsPanel.Location + new Point(0, VitalsPadding + row * VitalHeight);

        painter.DrawIcon(icon, corner + new Point(VitalsPadding, (VitalHeight - Painter.IconSize) / 2));
        painter.DrawBar(corner + new Point(VitalBarLeft, (VitalHeight - Painter.BarHeight) / 2), VitalBarWidth, vital.Share, color);
        painter.DrawText(vital.Value.ToString(), corner + new Point(VitalValueLeft, (VitalHeight - painter.LineHeight) / 2), Palette.Ink);
    }

    private void DrawItemName(Painter painter)
    {
        if (_namedItem is null || _nameTimeLeft == 0f)
            return;

        var position = new Point(_quickPanel.Center.X - painter.Measure(_namedItem.Name) / 2, _quickPanel.Top - painter.LineHeight - 4);

        painter.DrawOutlinedText(_namedItem.Name, position, Palette.Light, MathF.Min(1f, _nameTimeLeft / NameFadeDuration));
    }
}
