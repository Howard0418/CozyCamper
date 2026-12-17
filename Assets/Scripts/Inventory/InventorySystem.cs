using System.Collections.Generic;
using UnityEngine;

namespace CozyCamper
{
    /// <summary>
    /// 20-slot stacked inventory system (max 99 per stack) supporting all GDD resources and crafted items.
    /// </summary>
    public class InventorySystem
    {
        public const int MaxSlots = 20;
        public const int MaxStackSize = 99;

        private readonly ItemStack[] _slots = new ItemStack[MaxSlots];
        public IReadOnlyList<ItemStack> Slots => _slots;

        public int UsedSlots
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _slots.Length; i++)
                    if (!_slots[i].IsEmpty) count++;
                return count;
            }
        }

        public void ResetToStarter()
        {
            Clear();
            Add(ItemId.Wood, 6);
            Add(ItemId.Stone, 4);
            Add(ItemId.Fiber, 3);
            Add(ItemId.Berry, 3);
        }

        public void Clear()
        {
            for (int i = 0; i < _slots.Length; i++) _slots[i] = default;
        }

        public int GetCount(ItemId id)
        {
            int total = 0;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (!_slots[i].IsEmpty && _slots[i].Id == id) total += _slots[i].Count;
            }
            return total;
        }

        public bool Has(ItemId id, int amount) => amount <= 0 || GetCount(id) >= amount;

        public int Add(ItemId id, int amount)
        {
            if (amount <= 0) return 0;
            int remaining = amount;

            // First stack into existing matching slots
            for (int i = 0; i < _slots.Length && remaining > 0; i++)
            {
                if (!_slots[i].IsEmpty && _slots[i].Id == id && _slots[i].Count < MaxStackSize)
                {
                    int space = MaxStackSize - _slots[i].Count;
                    int add = Mathf.Min(space, remaining);
                    _slots[i].Count += add;
                    remaining -= add;
                }
            }

            // Then fill empty slots
            for (int i = 0; i < _slots.Length && remaining > 0; i++)
            {
                if (_slots[i].IsEmpty)
                {
                    int add = Mathf.Min(MaxStackSize, remaining);
                    _slots[i] = new ItemStack { Id = id, Count = add };
                    remaining -= add;
                }
            }

            int added = amount - remaining;
            if (added > 0) GameEvents.RaiseItemChanged(id, added);
            return added;
        }

        public bool TryConsume(ItemId id, int amount)
        {
            if (amount <= 0) return true;
            if (!Has(id, amount)) return false;

            int remaining = amount;
            for (int i = _slots.Length - 1; i >= 0 && remaining > 0; i--)
            {
                if (!_slots[i].IsEmpty && _slots[i].Id == id)
                {
                    int take = Mathf.Min(_slots[i].Count, remaining);
                    _slots[i].Count -= take;
                    if (_slots[i].Count <= 0) _slots[i] = default;
                    remaining -= take;
                }
            }

            GameEvents.RaiseItemChanged(id, -amount);
            return true;
        }

        public List<ItemStack> ExportNonEmpty()
        {
            var list = new List<ItemStack>();
            for (int i = 0; i < _slots.Length; i++)
            {
                if (!_slots[i].IsEmpty) list.Add(_slots[i]);
            }
            return list;
        }

        public void ImportStacks(List<ItemStack> stacks)
        {
            Clear();
            if (stacks == null) return;
            for (int i = 0; i < stacks.Count; i++)
            {
                if (!stacks[i].IsEmpty) Add(stacks[i].Id, stacks[i].Count);
            }
        }
    }
}
