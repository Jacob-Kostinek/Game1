using System;
using System.Collections.Generic;

namespace InfinityForge.Automation
{
    /// <summary>
    /// The permanent facility upgrade levels and what they do. Plain C#, no Unity objects.
    /// - Levels are per upgrade id. Bonuses are ADDITIVE relative to base values (level x effect), never compounding.
    /// - Safety limits: accuracy never exceeds the accuracy cap, and the respawn time never drops below a minimum
    ///   share of its base value.
    /// - Levels already owned are never reduced: if a config limit is lowered later, the saved level stays and
    ///   keeps working (the safety limits above still apply); only buying more is blocked. Saved levels of upgrades
    ///   that no longer exist in the config are kept aside and written back.
    /// - Character training is NOT part of this: robots never use it.
    /// The facility owns the purchase (it spends money and raises Changed, so production settles at the OLD rate
    /// first); this class holds the numbers.
    /// </summary>
    public sealed class FacilityUpgrades
    {
        /// <summary>Levels above this in a save are treated as damaged data and clamped.</summary>
        public const int MaxSupportedLevel = 100000;

        private readonly RangeSettings settings;
        private readonly Dictionary<string, int> levels = new Dictionary<string, int>();

        public FacilityUpgrades(RangeSettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public IReadOnlyList<UpgradeDefinition> Definitions => settings.Upgrades;

        public UpgradeDefinition Find(UpgradeKind kind)
        {
            foreach (UpgradeDefinition definition in settings.Upgrades)
                if (definition.kind == kind) return definition;
            return null;
        }

        public int GetLevel(UpgradeDefinition definition)
            => definition != null && definition.id != null && levels.TryGetValue(definition.id, out int level) ? level : 0;

        public int GetLevel(UpgradeKind kind) => GetLevel(Find(kind));

        public bool IsMaxed(UpgradeDefinition definition) => GetLevel(definition) >= definition.maxLevel;

        /// <summary>Cost of the next level: base x multiplier ^ level, rounded to whole money (same rule as lanes and robots).</summary>
        public double NextCost(UpgradeDefinition definition)
            => ShootingRangeFacility.ScaledCost(definition.baseCost, definition.costMultiplier, GetLevel(definition));

        // ---------- Effects ----------

        /// <summary>
        /// The total effect of a definition at a level: rewards/fire rate: a bonus fraction; respawn: the reduction
        /// fraction (limited by the minimum respawn share); accuracy: the added hit chance (limited by the cap);
        /// capacity: extra lanes or robots.
        /// </summary>
        public double EffectAt(UpgradeDefinition definition, int level)
        {
            if (definition == null || level <= 0) return 0d;
            double raw = level * definition.effectPerLevel;

            switch (definition.kind)
            {
                case UpgradeKind.FasterRespawn:
                    return Math.Min(raw, Math.Max(0d, 1d - settings.MinRespawnFraction));
                case UpgradeKind.RobotAccuracy:
                    return Math.Min(raw, Math.Max(0d, settings.AccuracyCap - settings.RobotAccuracy));
                case UpgradeKind.LaneCapacity:
                case UpgradeKind.RobotCapacity:
                    return Math.Round(raw);
                default:
                    return raw;
            }
        }

        public double CurrentEffect(UpgradeDefinition definition) => EffectAt(definition, GetLevel(definition));

        public double NextEffect(UpgradeDefinition definition) => EffectAt(definition, GetLevel(definition) + 1);

        public int ExtraLanes => (int)EffectAt(Find(UpgradeKind.LaneCapacity), GetLevel(UpgradeKind.LaneCapacity));
        public int ExtraRobots => (int)EffectAt(Find(UpgradeKind.RobotCapacity), GetLevel(UpgradeKind.RobotCapacity));

        /// <summary>Robot hit chance including the accuracy upgrade (never above the cap).</summary>
        public double EffectiveAccuracy => settings.RobotAccuracy + EffectAt(Find(UpgradeKind.RobotAccuracy), GetLevel(UpgradeKind.RobotAccuracy));

        /// <summary>What the calculator needs for the current levels.</summary>
        public ProductionModifiers Modifiers => BuildModifiers(null, 0);

        /// <summary>The modifiers if the given upgrade were one level higher (for "before / after" previews). Changes nothing.</summary>
        public ProductionModifiers ModifiersAfterPurchase(UpgradeKind kind) => BuildModifiers(kind, GetLevel(kind) + 1);

        private ProductionModifiers BuildModifiers(UpgradeKind? overrideKind, int overrideLevel)
        {
            double Effect(UpgradeKind kind)
            {
                int level = overrideKind.HasValue && overrideKind.Value == kind ? overrideLevel : GetLevel(kind);
                return EffectAt(Find(kind), level);
            }

            return new ProductionModifiers(
                damageBonus: 0d, // there is no facility-wide damage upgrade
                fireRateBonus: Effect(UpgradeKind.RobotFireRate),
                accuracyBonus: Effect(UpgradeKind.RobotAccuracy),
                rewardBonus: Effect(UpgradeKind.TargetRewards),
                respawnReduction: Effect(UpgradeKind.FasterRespawn));
        }

        // ---------- Purchasing (called by the facility) ----------

        /// <summary>What buying the next level would answer right now (Success = it would work). Changes nothing.</summary>
        public RangeResult PreviewBuy(UpgradeKind kind, double balance)
        {
            UpgradeDefinition definition = Find(kind);
            if (definition == null) return RangeResult.UnknownUpgrade;
            if (IsMaxed(definition)) return RangeResult.AtMaxLevel;
            return balance >= NextCost(definition) ? RangeResult.Success : RangeResult.NotEnoughMoney;
        }

        internal void AddLevel(UpgradeDefinition definition)
        {
            levels[definition.id] = Math.Min(MaxSupportedLevel, GetLevel(definition) + 1);
        }

        // ---------- Saving support ----------

        /// <summary>All stored levels (including levels of upgrades that no longer exist in the config).</summary>
        public Dictionary<string, int> ExportLevels()
        {
            var copy = new Dictionary<string, int>();
            foreach (KeyValuePair<string, int> entry in levels)
                if (entry.Value > 0) copy[entry.Key] = entry.Value;
            return copy;
        }

        /// <summary>Replaces the levels. Missing = all zero. Negative, missing-id or absurd values are repaired; nothing owned is reduced otherwise.</summary>
        public void RestoreLevels(IDictionary<string, int> saved)
        {
            levels.Clear();
            if (saved == null) return;
            foreach (KeyValuePair<string, int> entry in saved)
            {
                if (string.IsNullOrWhiteSpace(entry.Key)) continue;
                int level = Math.Min(MaxSupportedLevel, Math.Max(0, entry.Value));
                if (level > 0) levels[entry.Key.Trim()] = level;
            }
        }

        public void Reset() => levels.Clear();
    }
}
