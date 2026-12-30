using System;
using System.Collections.Generic;
using InfinityForge.Weapons;

namespace InfinityForge.Inventory
{
    /// <summary>Plain C# list of weapon instances with a capacity limit.</summary>
    public sealed class WeaponInventory
    {
        private readonly List<WeaponInstance> items = new List<WeaponInstance>();

        public int Capacity { get; private set; }
        public IReadOnlyList<WeaponInstance> Items => items;
        public int Count => items.Count;
        public bool IsFull => items.Count + ExtraCount() >= Capacity;

        /// <summary>Phase 10: gear (armour/accessories) shares this capacity. The gear store sets this so both item kinds count against one limit.</summary>
        public Func<int> ExtraCountSource;
        private int ExtraCount() { return ExtraCountSource != null ? ExtraCountSource() : 0; }
        public int TotalUsed => items.Count + ExtraCount();
        public void SetCapacity(int capacity) { Capacity = Math.Max(1, capacity); Changed?.Invoke(); }

        public event Action Changed;

        public WeaponInventory(int capacity)
        {
            Capacity = Math.Max(1, capacity);
        }

        /// <summary>Adds a weapon. Returns false if the inventory is full or the weapon is already in it.</summary>
        public bool TryAdd(WeaponInstance weapon)
        {
            if (weapon == null || IsFull || Find(weapon.Id) != null) return false;
            items.Add(weapon);
            Changed?.Invoke();
            return true;
        }

        public bool Remove(string id)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].Id != id) continue;
                items.RemoveAt(i);
                Changed?.Invoke();
                return true;
            }
            return false;
        }

        /// <summary>
        /// Replaces the weapon with id <paramref name="incomingId"/> by <paramref name="outgoing"/> in the SAME slot,
        /// in one step. Needs no free space (one weapon leaves, one arrives) and changes nothing on failure.
        /// Fails if the incoming weapon is not here, or the outgoing one is missing or already in the inventory.
        /// </summary>
        public bool TrySwap(string incomingId, WeaponInstance outgoing, out WeaponInstance incoming)
        {
            incoming = null;
            if (outgoing == null || incomingId == null || outgoing.Id == incomingId || Find(outgoing.Id) != null) return false;

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].Id != incomingId) continue;
                incoming = items[i];
                items[i] = outgoing;
                Changed?.Invoke();
                return true;
            }
            return false;
        }

        /// <summary>Removes every weapon (used when a save is reloaded).</summary>
        public void Clear()
        {
            if (items.Count == 0) return;
            items.Clear();
            Changed?.Invoke();
        }

        public WeaponInstance Find(string id)
        {
            for (int i = 0; i < items.Count; i++)
                if (items[i].Id == id) return items[i];
            return null;
        }
    }
}
