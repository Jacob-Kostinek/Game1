using System;
using System.Collections.Generic;
using InfinityForge.Weapons;
using UnityEngine;

namespace InfinityForge.Inventory
{
    [Serializable]
    public class RaritySellValue
    {
        public Rarity rarity;

        [Tooltip("Sell value of an item level 1 weapon of this rarity.")]
        public double baseValue;
    }

    /// <summary>
    /// Sell values and the sale confirmation rule. All numbers are preliminary and meant to be rebalanced
    /// from real drop rates and income. Later, roll quality and weapon upgrades may add to the value.
    /// Create via Assets > Create > Infinity Forge > Sell Value Config.
    /// </summary>
    [CreateAssetMenu(fileName = "SellValueConfig", menuName = "Infinity Forge/Sell Value Config")]
    public class SellValueConfig : ScriptableObject
    {
        public List<RaritySellValue> baseValues = new List<RaritySellValue>
        {
            new RaritySellValue { rarity = Rarity.Common,    baseValue = 10d },
            new RaritySellValue { rarity = Rarity.Uncommon,  baseValue = 30d },
            new RaritySellValue { rarity = Rarity.Rare,      baseValue = 100d },
            new RaritySellValue { rarity = Rarity.Epic,      baseValue = 500d },
            new RaritySellValue { rarity = Rarity.Legendary, baseValue = 5000d },
            new RaritySellValue { rarity = Rarity.Mythic,    baseValue = 50000d },
            new RaritySellValue { rarity = Rarity.Divine,    baseValue = 1000000d },
        };

        [Tooltip("Sell value is multiplied by this for every item level above 1 (growth ^ (level - 1)).")]
        public double itemLevelGrowth = 1.15d;

        [Tooltip("Weapons of this rarity or higher need a second click to confirm a sale.")]
        public Rarity confirmFromRarity = Rarity.Epic;

        /// <summary>Sell value for a weapon, rounded to a whole number. 0 if the rarity has no entry.</summary>
        public double GetValue(Rarity rarity, int itemLevel)
        {
            for (int i = 0; i < baseValues.Count; i++)
            {
                if (baseValues[i].rarity != rarity) continue;
                double levelMultiplier = Math.Pow(itemLevelGrowth, Math.Max(1, itemLevel) - 1);
                return Math.Round(baseValues[i].baseValue * levelMultiplier);
            }
            return 0d;
        }

        public bool RequiresConfirmation(Rarity rarity) => (int)rarity >= (int)confirmFromRarity;

        private void OnValidate()
        {
            if (itemLevelGrowth < 1d) itemLevelGrowth = 1d;
            for (int i = 0; i < baseValues.Count; i++)
                if (baseValues[i].baseValue < 0d) baseValues[i].baseValue = 0d;
        }
    }
}
