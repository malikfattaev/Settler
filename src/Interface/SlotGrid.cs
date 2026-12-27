using Microsoft.Xna.Framework;
using Settler.Items;

namespace Settler.Interface;

/// <summary>A block of backpack slots on the screen.</summary>
public class SlotGrid(Point origin, int firstSlot, int slotCount)
{
    public const int SlotSize = 26;
    public const int Gap = 2;
    public const int Columns = Backpack.QuickSlotCount;
    public const int Width = Columns * SlotSize + (Columns - 1) * Gap;

    private readonly Glow _glow = new(slotCount);

    /// <summary>Slot under the given point of the screen.</summary>
    public int? GetSlotAt(Point point)
    {
        for (var slot = firstSlot; slot < firstSlot + slotCount; slot++)
        {
            if (new Rectangle(GetPosition(slot), new Point(SlotSize)).Contains(point))
                return slot;
        }

        return null;
    }

    public void Update(float elapsed, Point pointer)
    {
        _glow.Update(elapsed, GetSlotAt(pointer) - firstSlot);
    }

    /// <param name="selection">Slot with the selection frame. A fraction puts the frame between two slots.</param>
    /// <param name="selectionOpacity">How well the frame is seen, from 0 to 1.</param>
    public void Draw(Painter painter, Backpack backpack, float selection = 0f, float selectionOpacity = 0f)
    {
        for (var slot = firstSlot; slot < firstSlot + slotCount; slot++)
            painter.DrawSlot(GetPosition(slot), _glow[slot - firstSlot]);

        // The frame overlaps the neighbours, so it goes over all the slots but under the items.
        painter.DrawSelection(origin.ToVector2() + new Vector2(selection * (SlotSize + Gap), 0f), selectionOpacity);

        for (var slot = firstSlot; slot < firstSlot + slotCount; slot++)
        {
            if (backpack[slot] is { } stack)
                painter.DrawStack(stack, GetPosition(slot));
        }
    }

    private Point GetPosition(int slot)
    {
        var index = slot - firstSlot;

        return origin + new Point(index % Columns, index / Columns) * new Point(SlotSize + Gap);
    }
}
