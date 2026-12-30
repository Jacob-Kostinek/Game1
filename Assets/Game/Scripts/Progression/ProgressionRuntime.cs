using System;
using System.Collections.Generic;
using InfinityForge.Economy;

namespace InfinityForge.Progression
{
    /// <summary>
    /// The single access point of the Phase 7 systems: balance, XP curve, attributes, skills, talents and the stat engine. Plain C# (no scene setup
    /// needed); the scene objects (character level, training, wallet, player health) are bound once by <see cref="ProgressionBinder"/>.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class ProgressionRuntime
    {
        private static bool initialised;
        private static CharacterXpCurve xpCurve;
        private static AttributeAllocation attributes;
        private static SkillState skills;
        private static TalentState talents;
        private static StatEngine stats;
        private static CharacterLevel level;
        private static CharacterUpgrades training;
        private static Wallet wallet;

        public static ProgressionBalance Balance => BalanceRuntime.Current;
        public static CharacterXpCurve XpCurve { get { Ensure(); return xpCurve; } }
        public static AttributeAllocation Attributes { get { Ensure(); return attributes; } }
        public static SkillState Skills { get { Ensure(); return skills; } }
        public static TalentState Talents { get { Ensure(); return talents; } }
        public static StatEngine Stats { get { Ensure(); return stats; } }
        public static CharacterLevel Level => level;
        public static CharacterUpgrades Training => training;
        public static Wallet Money => wallet;
        public static int CharacterLevelValue => level != null ? level.Level : 1;

        /// <summary>Raised when the bonuses (stats) changed. Use for UI refreshes (event driven; nothing polls).</summary>
        public static event Action StatsChanged;
        public static event Action<int> CharacterLevelUp;
        public static event Action<SkillDefinition, int> SkillLevelUp;
        public static event Action<SkillDefinition, int> SkillMilestone;
        public static event Action PointsChanged;

        private static void Ensure()
        {
            if (initialised) return;
            initialised = true;
            ProgressionBalance b = BalanceRuntime.Current;
            xpCurve = new CharacterXpCurve(b);
            attributes = new AttributeAllocation(() => CharacterLevelValue, () => BalanceRuntime.Current);
            skills = new SkillState(() => BalanceRuntime.Current);
            talents = new TalentState(() => CharacterLevelValue, () => BalanceRuntime.Current);
            stats = new StatEngine();
            stats.AddProvider(attributes);
            stats.AddProvider(new TrainingProvider(() => training));
            stats.AddProvider(skills);
            stats.AddProvider(talents);
            stats.AddProvider(new InfinityForge.Industry.ResearchProvider());
            InfinityForge.Extended.ExtendedRuntime.RegisterProviders(stats);   // Phase 10: gear, pets, mastery, collections, achievements, consumables, endgame

            attributes.Changed += OnBonusesChanged;
            attributes.PendingChanged += RaisePoints;
            talents.Changed += OnBonusesChanged;
            talents.PendingChanged += RaisePoints;
            skills.Changed += OnBonusesChanged;
            skills.LevelUp += (d, l) => SkillLevelUp?.Invoke(d, l);
            skills.MilestoneReached += (d, l) => SkillMilestone?.Invoke(d, l);
        }

        private static void OnBonusesChanged() { stats.Invalidate(); StatsChanged?.Invoke(); RaisePoints(); }
        private static void RaisePoints() => PointsChanged?.Invoke();

        /// <summary>Phase 9: other systems (research) call this when they changed the bonuses they provide.</summary>
        public static void NotifyBonusesChanged() { OnBonusesChanged(); }

        /// <summary>Bind the scene objects (called by ProgressionBinder, and by tests with plain objects).</summary>
        public static void Bind(CharacterLevel characterLevel, CharacterUpgrades characterTraining, Wallet playerWallet)
        {
            Ensure();
            if (level != null) { level.LevelUp -= OnLevelUp; level.Changed -= RaisePoints; }
            if (training != null) training.Changed -= OnBonusesChanged;
            level = characterLevel; training = characterTraining; wallet = playerWallet;
            if (level != null) { level.LevelUp += OnLevelUp; level.Changed += RaisePoints; }
            if (training != null) training.Changed += OnBonusesChanged;
            stats.Invalidate(); StatsChanged?.Invoke(); RaisePoints();
        }

        private static void OnLevelUp(int newLevel) { CharacterLevelUp?.Invoke(newLevel); RaisePoints(); }

        // ---------------- gameplay accessors (all go through the one engine) ----------------
        public static double CombatMoney(double baseMoney) => Math.Max(0d, baseMoney * Stats.Get(StatId.CombatMoney));
        public static double CharacterXpGain(double baseXp) => Math.Max(0d, baseXp * Stats.Get(StatId.CharacterXp));
        private static double xpRemainder;

        /// <summary>Character XP for a kill, whole numbers. The fractional part is carried to the next kill, so small percentage bonuses are never rounded away.</summary>
        public static long CharacterXpWhole(double baseXp)
        {
            double total = CharacterXpGain(baseXp) + xpRemainder;
            long whole = total >= long.MaxValue / 4d ? long.MaxValue / 4L : (long)Math.Floor(total);
            xpRemainder = total - whole;
            if (xpRemainder < 0d || double.IsNaN(xpRemainder)) xpRemainder = 0d;
            return Math.Max(0L, whole);
        }

        public static double SellValue(double baseValue) => Math.Max(0d, baseValue * Stats.Get(StatId.SellValue));
        public static double DropChance(double baseChance) => Math.Min(1d, Math.Max(0d, baseChance * Stats.Get(StatId.EquipmentDropChance)));
        public static double RarityBonus => Stats.Get(StatId.RarityWeighting);
        public static double DamageReduction => StatMath.DamageReduction(Stats.Get(StatId.Defense), Balance.defenseConstant, Balance.maxDamageReduction);

        /// <summary>Skill XP after the talent bonus and global balance multiplier. Skill bonuses never boost skill XP.</summary>
        public static double SkillXpAmount(double baseXp) => Math.Max(0d, baseXp * Stats.Get(StatId.SkillXp) * Balance.skillXpGlobalMultiplier);

        public static void GrantSkillXp(string skillId, double baseXp, double lifetimeUnits = 0d)
        {
            if (!(baseXp > 0d)) return;
            Skills.AddXp(skillId, SkillXpAmount(baseXp), lifetimeUnits);
        }

        // ---------------- rarity (display and simulation) ----------------
        private static double[] rarityWeights;
        public static readonly double[] DesignRarityWeights = { 60d, 25d, 10d, 4d, 0.9d, 0.099d, 0.001d };

        /// <summary>The configured base rarity weights (Common..Divine). Falls back to the design values until the loot spawner registers the real ones.</summary>
        public static double[] RarityWeights => rarityWeights ?? DesignRarityWeights;

        public static void RegisterRarityWeights(InfinityForge.Weapons.WeaponGenerationConfig config)
        {
            if (config == null) return;
            var w = new double[7];
            for (int i = 0; i < config.tiers.Count; i++)
            {
                int idx = (int)config.tiers[i].rarity;
                if (idx >= 0 && idx < w.Length && config.tiers[i].dropWeight > 0d) w[idx] = config.tiers[i].dropWeight;
            }
            rarityWeights = w;
        }

        /// <summary>Probability of every rarity for a rarity bonus B (0 = the configured base chances).</summary>
        public static double[] RarityProbabilities(double bonus)
        {
            double[] weights = new double[RarityWeights.Length], probs = new double[RarityWeights.Length];
            StatMath.AdjustedWeights(RarityWeights, bonus, Balance.rarityBonusSoftCap, weights);
            StatMath.Normalize(weights, probs);
            return probs;
        }

        // ---------------- respec ----------------
        public static double AttributeRespecCost => StatMath.RespecCost(Balance.attributeRespecBase, CharacterLevelValue, Balance.respecCostExponent, Balance.freeRespecUntilLevel);
        public static double TalentRespecCost => StatMath.RespecCost(Balance.talentRespecBase, CharacterLevelValue, Balance.respecCostExponent, Balance.freeRespecUntilLevel);

        public static bool TryRespecAttributes()
        {
            if (Attributes.TotalAllocated == 0 && Attributes.TotalPending == 0) return false;
            double cost = AttributeRespecCost;
            if (cost > 0d && (wallet == null || !wallet.TrySpend(cost))) return false;
            Attributes.ResetAllocated();
            return true;
        }

        public static bool TryRespecTalents()
        {
            if (Talents.SpentConfirmed == 0 && Talents.SpentPending == 0) return false;
            double cost = TalentRespecCost;
            if (cost > 0d && (wallet == null || !wallet.TrySpend(cost))) return false;
            Talents.ResetAll();
            return true;
        }

        // ---------------- save migration helpers ----------------
        /// <summary>
        /// Old saves used a different XP curve. A level must never go DOWN: if the new curve would give a lower level than the old curve did for the same
        /// XP, the XP is raised to the same position inside the same level on the new curve (never lowered). Returns the XP to use.
        /// </summary>
        public static long MigrateLegacyXp(long savedXp, ProgressionBalance b = null)
        {
            if (savedXp <= 0L) return 0L;
            b = b ?? Balance;
            var legacy = new LegacyLevelCurve();
            var legacyLevel = new CharacterLevel(legacy);
            legacyLevel.SetTotalXp(savedXp);
            var next = new CharacterXpCurve(b);
            int newLevel = next.LevelForXp(savedXp);
            if (newLevel >= legacyLevel.Level) return savedXp;
            int L = legacyLevel.Level;
            double fraction = legacyLevel.XpForNextLevel > 0L ? (double)legacyLevel.XpIntoLevel / legacyLevel.XpForNextLevel : 0d;
            long start = next.CumulativeXp(L);
            long span = next.XpToNextLevel(L);
            long migrated = start + (long)Math.Floor(span * Math.Min(0.999d, Math.Max(0d, fraction)));
            return Math.Max(savedXp, migrated);
        }

        /// <summary>Tests: forget everything (used by self-tests that must not leak state).</summary>
        public static void ResetForTest()
        {
            initialised = false;
            level = null; training = null; wallet = null;
        }
    }
}
