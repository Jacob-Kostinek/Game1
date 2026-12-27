using System;
using System.Collections.Generic;
using InfinityForge.Economy;

namespace InfinityForge.Progression
{
    /// <summary>
    /// Rules and state for permanent character upgrades: current level of each upgrade, purchase, and the
    /// resulting stat multipliers. Contains no scene code. Levels are keyed by the upgrade's permanent id.
    /// </summary>
    public class CharacterUpgrades
    {
        private readonly IReadOnlyList<CharacterUpgradeDefinition> definitions;
        private readonly Dictionary<string, int> levels = new Dictionary<string, int>();

        public event Action Changed;

        public CharacterUpgrades(IReadOnlyList<CharacterUpgradeDefinition> definitions)
        {
            this.definitions = definitions ?? Array.Empty<CharacterUpgradeDefinition>();
        }

        /// <summary>Levels by upgrade id (for the save system).</summary>
        public IReadOnlyDictionary<string, int> Levels => levels;

        public int GetLevel(CharacterUpgradeDefinition upgrade)
        {
            return upgrade != null && levels.TryGetValue(upgrade.id, out int level) ? level : 0;
        }

        /// <summary>Sets every upgrade back to level 0 (used when a save is reloaded).</summary>
        public void ResetAll()
        {
            levels.Clear();
            Changed?.Invoke();
        }

        public void SetLevel(string id, int level)
        {
            if (string.IsNullOrEmpty(id)) return;
            levels[id] = Math.Max(0, level);
            Changed?.Invoke();
        }

        public bool IsMaxed(CharacterUpgradeDefinition upgrade)
        {
            return upgrade.maxLevel > 0 && GetLevel(upgrade) >= upgrade.maxLevel;
        }

        public double NextCost(CharacterUpgradeDefinition upgrade) => upgrade.CostAtLevel(GetLevel(upgrade));

        public bool CanPurchase(CharacterUpgradeDefinition upgrade, Wallet wallet)
        {
            return upgrade != null && !string.IsNullOrEmpty(upgrade.id)
                   && !IsMaxed(upgrade) && wallet.CanAfford(NextCost(upgrade));
        }

        public bool TryPurchase(CharacterUpgradeDefinition upgrade, Wallet wallet)
        {
            if (!CanPurchase(upgrade, wallet)) return false;
            if (!wallet.TrySpend(NextCost(upgrade))) return false;

            levels[upgrade.id] = GetLevel(upgrade) + 1;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Total additive bonus (0.15 = +15%) from all upgrades that improve the given stat.</summary>
        public double GetBonus(CharacterStat stat)
        {
            double total = 0d;
            foreach (CharacterUpgradeDefinition upgrade in definitions)
            {
                if (upgrade != null && upgrade.stat == stat) total += upgrade.bonusPerLevel * GetLevel(upgrade);
            }
            return total;
        }

        /// <summary>Multiplier to apply to the stat: 1 + total bonus.</summary>
        public double GetMultiplier(CharacterStat stat) => 1d + GetBonus(stat);
    }
}
