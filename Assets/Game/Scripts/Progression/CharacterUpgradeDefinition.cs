using System;
using UnityEngine;

namespace InfinityForge.Progression
{
    /// <summary>
    /// One permanent CHARACTER upgrade (training). Benefits every weapon the player equips, but not robots.
    /// This is separate from per-weapon upgrades, which will belong to individual weapon instances later.
    /// Create via Assets > Create > Infinity Forge > Character Upgrade.
    /// </summary>
    [CreateAssetMenu(fileName = "CharacterUpgrade", menuName = "Infinity Forge/Character Upgrade")]
    public class CharacterUpgradeDefinition : ScriptableObject
    {
        [Tooltip("Permanent unique id used in save files. Never change or reuse it, e.g. char_damage_training.")]
        public string id;

        public string displayName = "Upgrade";

        [Tooltip("Shown on the character page. Leave empty to use an automatic description.")]
        [TextArea] public string description;

        public CharacterStat stat;

        [Tooltip("Cost of the first level.")]
        [Min(0f)] public double baseCost = 2500d;

        [Tooltip("Each level costs this many times the previous level. 1.25 = +25% per level.")]
        [Min(1f)] public double costGrowthPerLevel = 1.25d;

        [Tooltip("Bonus added per level. 0.05 = +5%. Bonuses within one upgrade add together.")]
        public double bonusPerLevel = 0.05d;

        [Tooltip("0 means unlimited levels.")]
        [Min(0)] public int maxLevel = 0;

        /// <summary>Cost of buying the next level when the upgrade is currently at currentLevel. Rounded to whole money.</summary>
        public double CostAtLevel(int currentLevel)
        {
            return Math.Round(baseCost * Math.Pow(costGrowthPerLevel, Math.Max(0, currentLevel)));
        }
    }
}
