using Microsoft.Xna.Framework;
using Settler.Items;

namespace Settler.Interface;

/// <summary>A block of backpack slots on the screen.</summary>
public readonly record struct SlotGrid(Point Origin, int FirstSlot, int SlotCount)
{
    public const int SlotSize = 26;
    public const int Columns = Backpack.QuickSlotCount;
    public const int Width = Columns * SlotSize + (Columns - 1) * Gap;

    private const int Gap = 2;

    /// <summary>Slot under the given point of the screen.</summary>
    public int? GetSlotAt(Point point)
    {
        for (var slot = FirstSlot; slot < FirstSlot + SlotCount; slot++)
        {
            if (new Rectangle(GetPosition(slot), new Point(SlotSize)).Contains(point))
                return slot;
        }

        return null;
    }

    public void Draw(Painter painter, Backpack backpack, Point pointer)
    {
        var hovered = GetSlotAt(pointer);

        for (var slot = FirstSlot; slot < FirstSlot + SlotCount; slot++)
            painter.DrawSlot(GetPosition(slot), slot == hovered);

        // The highlight overlaps the neighbours, so it goes over all the slots but under the items.
        if (backpack.SelectedQuickSlot >= FirstSlot && backpack.SelectedQuickSlot < FirstSlot + SlotCount)
            painter.DrawSelection(GetPosition(backpack.SelectedQuickSlot));

        for (var slot = FirstSlot; slot < FirstSlot + SlotCount; slot++)
        {
            if (backpack[slot] is { } stack)
                painter.DrawStack(stack, GetPosition(slot));
        }
    }

    private Point GetPosition(int slot)
    {
        var index = slot - FirstSlot;

        return Origin + new Point(index % Columns, index / Columns) * new Point(SlotSize + Gap);
    }
}
