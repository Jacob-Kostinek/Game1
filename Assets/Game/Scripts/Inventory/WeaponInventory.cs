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
        public bool IsFull => items.Count >= Capacity;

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
