using System;
using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.Weapons
{
    /// <summary>One rarity tier: display, drop weight and the stat roll range.</summary>
    [Serializable]
    public class RarityTier
    {
        public Rarity rarity;
        public string displayName;
        public Color color = Color.white;

        [Tooltip("Relative drop weight when an equipment drop happens. Weights are not required to add up to 100. Example: 60 means 60% if all weights add up to 100.")]
        public double dropWeight;

        [Tooltip("Lowest stat multiplier this rarity can roll (1 = the definition's base value).")]
        public double minRollMultiplier = 1d;

        [Tooltip("Highest stat multiplier this rarity can roll. Neighbouring rarities should overlap.")]
        public double maxRollMultiplier = 1d;
    }

    /// <summary>
    /// All balance values for generating weapon instances: rarity table (drop weights and roll ranges)
    /// and item level scaling. Rarity and item level are independent: item level scales a weapon's power
    /// exponentially, rarity adds a smaller multiplier on top, so a high level Common can beat a low level Legendary.
    /// Create via Assets > Create > Infinity Forge > Weapon Generation Config.
    /// </summary>
    [CreateAssetMenu(fileName = "WeaponGenerationConfig", menuName = "Infinity Forge/Weapon Generation Config")]
    public class WeaponGenerationConfig : ScriptableObject
    {
        [Tooltip("One entry per rarity. Order here is the order of the weighted roll.")]
        public List<RarityTier> tiers = DefaultTiers();

        [Tooltip("Damage is multiplied by this for every item level above 1 (growth ^ (level - 1)).")]
        public double damageGrowthPerItemLevel = 1.10d;

        [Tooltip("Fire rate is multiplied by this for every item level above 1. Keep this small.")]
        public double fireRateGrowthPerItemLevel = 1.01d;

        [Tooltip("How strongly the rarity roll affects fire rate compared with damage. 1 = same as damage, 0.25 = a quarter as strongly, 0 = none.")]
        public double fireRateRollStrength = 0.25d;

        [Min(1)] public int maxItemLevel = 270;

        public static List<RarityTier> DefaultTiers() => new List<RarityTier>
        {
            Tier(Rarity.Common,    "Common",    new Color(0.65f, 0.65f, 0.65f), 60d,    0.80d, 1.00d),
            Tier(Rarity.Uncommon,  "Uncommon",  new Color(0.30f, 0.80f, 0.30f), 25d,    0.90d, 1.15d),
            Tier(Rarity.Rare,      "Rare",      new Color(0.25f, 0.50f, 1.00f), 10d,    1.00d, 1.30d),
            Tier(Rarity.Epic,      "Epic",      new Color(0.65f, 0.30f, 0.90f), 4d,     1.15d, 1.50d),
            Tier(Rarity.Legendary, "Legendary", new Color(1.00f, 0.80f, 0.20f), 0.9d,   1.30d, 1.75d),
            Tier(Rarity.Mythic,    "Mythic",    new Color(0.90f, 0.15f, 0.15f), 0.099d, 1.50d, 2.10d),
            Tier(Rarity.Divine,    "Divine",    new Color(1.00f, 0.50f, 0.85f), 0.001d, 1.75d, 2.60d),
        };

        private static RarityTier Tier(Rarity r, string name, Color c, double w, double min, double max)
            => new RarityTier { rarity = r, displayName = name, color = c, dropWeight = w, minRollMultiplier = min, maxRollMultiplier = max };

        public RarityTier GetTier(Rarity rarity)
        {
            for (int i = 0; i < tiers.Count; i++)
                if (tiers[i].rarity == rarity) return tiers[i];
            throw new InvalidOperationException($"WeaponGenerationConfig has no tier for rarity {rarity}.");
        }

        public int ClampItemLevel(int level) => Math.Max(1, Math.Min(level, maxItemLevel));

        public double DamageLevelMultiplier(int itemLevel)
            => Math.Pow(damageGrowthPerItemLevel, ClampItemLevel(itemLevel) - 1);

        public double FireRateLevelMultiplier(int itemLevel)
            => Math.Pow(fireRateGrowthPerItemLevel, ClampItemLevel(itemLevel) - 1);

        /// <summary>Sum of all drop weights above zero.</summary>
        public double TotalDropWeight()
        {
            double total = 0d;
            for (int i = 0; i < tiers.Count; i++)
                if (tiers[i].dropWeight > 0d) total += tiers[i].dropWeight;
            return total;
        }

        private void OnValidate()
        {
            if (damageGrowthPerItemLevel < 1d) damageGrowthPerItemLevel = 1d;
            if (fireRateGrowthPerItemLevel < 1d) fireRateGrowthPerItemLevel = 1d;
            if (fireRateRollStrength < 0d) fireRateRollStrength = 0d;

            for (int i = 0; i < tiers.Count; i++)
            {
                RarityTier t = tiers[i];
                if (t.dropWeight < 0d) t.dropWeight = 0d;
                if (t.minRollMultiplier < 0.01d) t.minRollMultiplier = 0.01d;
                if (t.maxRollMultiplier < t.minRollMultiplier) t.maxRollMultiplier = t.minRollMultiplier;
            }

            // Design rule: neighbouring rarities overlap (a good Epic can beat a bad Legendary).
            for (int r = 0; r < 6; r++)
            {
                RarityTier lower = Find((Rarity)r);
                RarityTier higher = Find((Rarity)(r + 1));
                if (lower != null && higher != null && lower.maxRollMultiplier < higher.minRollMultiplier)
                    Debug.LogWarning($"{name}: {lower.rarity} and {higher.rarity} roll ranges do not overlap.", this);
            }
        }

        private RarityTier Find(Rarity rarity)
        {
            for (int i = 0; i < tiers.Count; i++)
                if (tiers[i].rarity == rarity) return tiers[i];
            return null;
        }
    }
}
