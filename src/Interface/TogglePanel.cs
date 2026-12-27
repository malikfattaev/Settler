using System;
using Microsoft.Xna.Framework;

namespace Settler.Interface;

/// <summary>Column of buttons that turn settings on and off. The ones that are on have a golden frame, the rest are dimmed.</summary>
public class TogglePanel
{
    private const int Padding = 7;
    private const float OffOpacity = 0.45f;

    private readonly Toggle[] _toggles;
    private readonly Rectangle _area;
    private readonly Glow _glow;

    // How far each button has turned on, from 0 to 1.
    private readonly Glow[] _activity;

    /// <param name="corner">Top left corner of the panel.</param>
    public TogglePanel(Point corner, GameSettings settings)
    {
        _toggles =
        [
            new Toggle(Icon.Tile, Labels.TileHighlight, Key.G, () => settings.IsTileHighlightOn, isOn => settings.IsTileHighlightOn = isOn),
            new Toggle(Icon.Cursor, Labels.WorldCursor, null, () => settings.IsWorldCursorOn, isOn => settings.IsWorldCursorOn = isOn)
        ];

        var height = _toggles.Length * (SlotGrid.SlotSize + SlotGrid.Gap) - SlotGrid.Gap + Padding * 2;

        _area = new Rectangle(corner, new Point(SlotGrid.SlotSize + Padding * 2, height));
        _glow = new Glow(_toggles.Length);
        _activity = new Glow[_toggles.Length];

        for (var i = 0; i < _toggles.Length; i++)
            _activity[i] = new Glow(1);
    }

    /// <summary>Flips the settings whose keys are pressed. Works with the backpack closed too.</summary>
    public void UpdateKeys()
    {
        foreach (var toggle in _toggles)
        {
            if (toggle.Key is { } key && PhysicalKeyboard.IsKeyPressed(key))
                toggle.Flip();
        }
    }

    public void Update(float elapsed, Pointer pointer)
    {
        var hovered = GetIndexAt(pointer.Position);

        if (pointer.IsLeftPressed && hovered is { } pressed)
            _toggles[pressed].Flip();

        _glow.Update(elapsed, hovered);

        for (var i = 0; i < _toggles.Length; i++)
            _activity[i].Update(elapsed, _toggles[i].IsOn() ? 0 : null);
    }

    public void Draw(Painter painter)
    {
        painter.DrawPanel(_area);

        for (var i = 0; i < _toggles.Length; i++)
        {
            var slot = GetSlot(i);
            var activity = _activity[i][0];

            painter.DrawSlot(slot.Location, _glow[i]);
            painter.DrawSelection(slot.Location.ToVector2(), activity);
            painter.DrawIcon(_toggles[i].Icon, slot.Location + new Point((SlotGrid.SlotSize - Painter.IconSize) / 2), MathHelper.Lerp(OffOpacity, 1f, activity));
        }
    }

    /// <summary>Name, state and key of the button under the pointer.</summary>
    public string GetHintAt(Point pointer)
    {
        if (GetIndexAt(pointer) is not { } index)
            return null;

        var toggle = _toggles[index];
        var hint = $"{toggle.Name}: {(toggle.IsOn() ? Labels.On : Labels.Off)}";

        return toggle.Key is { } key ? $"{hint} ({key})" : hint;
    }

    private int? GetIndexAt(Point point)
    {
        for (var i = 0; i < _toggles.Length; i++)
        {
            if (GetSlot(i).Contains(point))
                return i;
        }

        return null;
    }

    private Rectangle GetSlot(int index)
    {
        var top = _area.Y + Padding + index * (SlotGrid.SlotSize + SlotGrid.Gap);

        return new Rectangle(_area.X + Padding, top, SlotGrid.SlotSize, SlotGrid.SlotSize);
    }

    private record Toggle(Icon Icon, string Name, Key? Key, Func<bool> IsOn, Action<bool> Set)
    {
        public void Flip()
        {
            Set(!IsOn());
        }
    }
}
