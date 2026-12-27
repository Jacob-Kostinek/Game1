using System;
using System.Collections.Generic;
using InfinityForge.Utilities;
using InfinityForge.Weapons;
using UnityEngine;

namespace InfinityForge.Loot
{
    [Serializable]
    public class WeaponDropEntry
    {
        public WeaponDefinition definition;

        [Tooltip("Relative chance of this weapon type being the one that drops.")]
        public double weight = 1d;
    }

    /// <summary>
    /// What one enemy type can drop. Later, arenas and dimensions get their own tables.
    /// Create via Assets > Create > Infinity Forge > Loot Table Config.
    /// </summary>
    [CreateAssetMenu(fileName = "LootTableConfig", menuName = "Infinity Forge/Loot Table Config")]
    public class LootTableConfig : ScriptableObject
    {
        [Tooltip("Chance (0 to 1) that a kill drops a weapon. 0.05 = 5%.")]
        public double equipmentDropChance = 0.05d;

        [Tooltip("Item level of dropped weapons.")]
        [Min(1)] public int itemLevel = 1;

        public List<WeaponDropEntry> weapons = new List<WeaponDropEntry>();

        /// <summary>Picks a weapon type by weight. Returns null if the table has no valid entries.</summary>
        public WeaponDefinition PickDefinition(IRandomSource random)
        {
            double total = 0d;
            for (int i = 0; i < weapons.Count; i++)
                if (weapons[i].definition != null && weapons[i].weight > 0d) total += weapons[i].weight;
            if (total <= 0d) return null;

            double pick = random.NextDouble() * total;
            WeaponDefinition last = null;
            for (int i = 0; i < weapons.Count; i++)
            {
                WeaponDropEntry entry = weapons[i];
                if (entry.definition == null || entry.weight <= 0d) continue;
                last = entry.definition;
                pick -= entry.weight;
                if (pick < 0d) return entry.definition;
            }
            return last;
        }

        private void OnValidate()
        {
            if (equipmentDropChance < 0d) equipmentDropChance = 0d;
            if (equipmentDropChance > 1d) equipmentDropChance = 1d;
        }
    }
}
