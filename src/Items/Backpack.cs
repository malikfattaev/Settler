using System;
using System.Linq;

namespace Settler.Items;

/// <summary>Slots with everything the hero carries. The first ones are the quick slots.</summary>
public class Backpack
{
    public const int QuickSlotCount = 6;
    public const int StorageSlotCount = 24;

    private static readonly int[] QuickSlots = [.. Enumerable.Range(0, QuickSlotCount)];
    private static readonly int[] StorageSlots = [.. Enumerable.Range(QuickSlotCount, StorageSlotCount)];

    // Found and crafted items go to the storage, the quick slots are for what the player puts there.
    private static readonly int[] StorageFirst = [.. StorageSlots, .. QuickSlots];
    private static readonly int[] QuickFirst = [.. QuickSlots, .. StorageSlots];

    private readonly ItemStack?[] _slots = new ItemStack?[QuickSlotCount + StorageSlotCount];

    private int _selectedQuickSlot;

    public ItemStack? this[int slot] => _slots[slot];

    /// <summary>Stack taken out of its slot to be moved to another one.</summary>
    public ItemStack? Held { get; private set; }

    /// <summary>Number of the last selected quick slot. Goes around in a circle.</summary>
    public int SelectedQuickSlot
    {
        get => _selectedQuickSlot;
        set
        {
            _selectedQuickSlot = (value % QuickSlotCount + QuickSlotCount) % QuickSlotCount;
            HasSelection = true;
        }
    }

    /// <summary>Whether any quick slot is selected. Without it the hero's hands are empty.</summary>
    public bool HasSelection { get; private set; } = true;

    /// <summary>What the hero has in the hands.</summary>
    public ItemStack? Selected => HasSelection ? _slots[SelectedQuickSlot] : null;

    /// <summary>Leaves the hero with empty hands until a quick slot is selected again.</summary>
    public void Deselect()
    {
        HasSelection = false;
    }

    public int Count(Item item)
    {
        return _slots.Sum(stack => stack?.Item == item ? stack.Value.Count : 0);
    }

    public bool HasRoomFor(Item item)
    {
        return _slots.Any(slot => GetRoom(slot, item) > 0);
    }

    /// <summary>Adds a found item to a stack of the same kind, or puts it into the first empty slot of the storage.</summary>
    /// <returns>False if there is no room for it.</returns>
    public bool TryPickUp(Item item)
    {
        return TryAdd(new ItemStack(item, 1), StorageFirst);
    }

    /// <summary>Takes one item away.</summary>
    /// <returns>False if there is none.</returns>
    public bool TryTake(Item item)
    {
        if (Count(item) == 0)
            return false;

        Remove(new ItemStack(item, 1));

        return true;
    }

    /// <summary>Puts the whole stack into the backpack, starting with the quick slots, or nothing if there is not enough room.</summary>
    public bool TryAdd(ItemStack stack)
    {
        return TryAdd(stack, QuickFirst);
    }

    /// <summary>Turns the ingredients into the result. Changes nothing if they are missing or the result does not fit.</summary>
    public bool TryCraft(Recipe recipe)
    {
        if (!recipe.HasIngredients(this))
            return false;

        var before = _slots.ToArray();

        foreach (var ingredient in recipe.Ingredients)
            Remove(ingredient);

        if (TryAdd(recipe.Result, StorageFirst))
            return true;

        before.CopyTo(_slots, 0);

        return false;
    }

    /// <summary>Takes the stack out of the slot, puts the held one there, or swaps them.</summary>
    public void MoveHeld(int slot)
    {
        if (Held is { } held && _slots[slot]?.Item == held.Item)
        {
            var moved = Math.Min(held.Count, GetRoom(_slots[slot], held.Item));

            // A full stack of the same item can still be exchanged for the held one.
            if (moved > 0)
            {
                PutHeld(slot, moved);
                return;
            }
        }

        (Held, _slots[slot]) = (_slots[slot], Held);
    }

    /// <summary>Takes half of the stack, or puts a single held item into the slot.</summary>
    public void SplitHeld(int slot)
    {
        if (Held is { } held)
        {
            if (GetRoom(_slots[slot], held.Item) > 0)
                PutHeld(slot, 1);
        }
        else if (_slots[slot] is { } stack)
        {
            var half = (stack.Count + 1) / 2;

            Held = stack with { Count = half };
            _slots[slot] = Reduce(stack, half);
        }
    }

    /// <summary>Sends the stack from the quick slots to the storage or back.</summary>
    public void MoveAcross(int slot)
    {
        if (_slots[slot] is not { } stack)
            return;

        _slots[slot] = null;

        var isQuick = slot < QuickSlotCount;
        var rest = isQuick
            ? Distribute(stack, StorageSlots)
            : Distribute(stack, QuickSlots);

        if (rest > 0)
            _slots[slot] = stack with { Count = rest };
    }

    /// <summary>Puts the held stack back into the backpack.</summary>
    /// <returns>False if there is no room for it.</returns>
    public bool TryReturnHeld()
    {
        if (Held is { } held && !TryAdd(held))
            return false;

        Held = null;

        return true;
    }

    private static int GetRoom(ItemStack? slot, Item item)
    {
        if (slot is not { } stack)
            return item.StackSize;

        return stack.Item == item ? item.StackSize - stack.Count : 0;
    }

    private static ItemStack? Reduce(ItemStack stack, int count)
    {
        return stack.Count > count ? stack with { Count = stack.Count - count } : null;
    }

    private void PutHeld(int slot, int count)
    {
        var held = Held.Value;

        _slots[slot] = held with { Count = (_slots[slot]?.Count ?? 0) + count };
        Held = Reduce(held, count);
    }

    private void Remove(ItemStack ingredient)
    {
        var left = ingredient.Count;

        for (var slot = 0; slot < _slots.Length && left > 0; slot++)
        {
            if (_slots[slot] is not { } stack || stack.Item != ingredient.Item)
                continue;

            var taken = Math.Min(left, stack.Count);

            _slots[slot] = Reduce(stack, taken);
            left -= taken;
        }
    }

    private bool TryAdd(ItemStack stack, int[] slots)
    {
        if (slots.Sum(slot => GetRoom(_slots[slot], stack.Item)) < stack.Count)
            return false;

        Distribute(stack, slots);

        return true;
    }

    /// <summary>Tops up stacks of the same item in the given slots, then fills the empty ones, both in the given order.</summary>
    /// <returns>Number of items that did not fit.</returns>
    private int Distribute(ItemStack stack, int[] slots)
    {
        var left = stack.Count;

        foreach (var isFillingEmpty in new[] { false, true })
        {
            foreach (var slot in slots)
            {
                if (_slots[slot] is null != isFillingEmpty)
                    continue;

                var added = Math.Min(left, GetRoom(_slots[slot], stack.Item));

                if (added == 0)
                    continue;

                _slots[slot] = stack with { Count = (_slots[slot]?.Count ?? 0) + added };
                left -= added;
            }
        }

        return left;
    }
}
