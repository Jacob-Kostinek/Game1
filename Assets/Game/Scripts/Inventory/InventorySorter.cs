using System;
using System.Collections.Generic;
using InfinityForge.Weapons;

namespace InfinityForge.Inventory
{
    public enum InventorySortKey
    {
        /// <summary>Order the weapons entered the inventory (an unequipped weapon counts as newly added).</summary>
        Recent,
        Rarity,
        ItemLevel,
        BaseDps,
        RollQuality,
        SellValue
    }

    /// <summary>
    /// Sorts weapons for DISPLAY only. It returns a new list and never changes the inventory, ownership,
    /// instance ids or weapon data. Equal values are ordered newest first so the result is stable.
    /// </summary>
    public static class InventorySorter
    {
        private struct Entry
        {
            public WeaponInstance Weapon;
            public int AcquisitionIndex;
            public double Value;
        }

        public static List<WeaponInstance> Sort(IReadOnlyList<WeaponInstance> items, InventorySortKey key,
            bool descending, Func<WeaponInstance, double> sellValue)
        {
            var entries = new Entry[items.Count];
            for (int i = 0; i < entries.Length; i++)
            {
                entries[i] = new Entry
                {
                    Weapon = items[i],
                    AcquisitionIndex = i,
                    Value = ValueOf(items[i], i, key, sellValue)
                };
            }

            Array.Sort(entries, (a, b) =>
            {
                int result = a.Value.CompareTo(b.Value);
                if (result == 0) return b.AcquisitionIndex.CompareTo(a.AcquisitionIndex); // newest first
                return descending ? -result : result;
            });

            var sorted = new List<WeaponInstance>(entries.Length);
            foreach (Entry entry in entries) sorted.Add(entry.Weapon);
            return sorted;
        }

        private static double ValueOf(WeaponInstance weapon, int index, InventorySortKey key, Func<WeaponInstance, double> sellValue)
        {
            switch (key)
            {
                case InventorySortKey.Rarity: return (int)weapon.Rarity;
                case InventorySortKey.ItemLevel: return weapon.ItemLevel;
                case InventorySortKey.BaseDps: return weapon.Damage * weapon.ShotsPerSecond;
                case InventorySortKey.RollQuality: return WeaponRollQuality.Overall(weapon);
                case InventorySortKey.SellValue: return sellValue != null ? sellValue(weapon) : 0d;
                default: return index; // Recent
            }
        }
    }
}
