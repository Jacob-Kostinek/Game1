using System;
using UnityEngine;

namespace InfinityForge.Progression
{
    /// <summary>The twelve allocatable character attributes. Values are permanent (saved by NAME, but keep the numbers stable too).</summary>
    public enum AttributeId
    {
        Power = 0, Vitality = 1, Defense = 2, Agility = 3, Dexterity = 4, Precision = 5,
        Ferocity = 6, Luck = 7, Fortune = 8, Intelligence = 9, Engineering = 10, Recovery = 11
    }

    /// <summary>
    /// EVERY Phase 7 balancing number in one place (character XP anchors, attribute strengths, crit, defense, caps, respec costs, skill XP sources).
    /// The defaults are the director's approved initial values. An optional <see cref="ProgressionConfig"/> asset in a Resources folder overrides them
    /// without code changes. Nothing else in the game hard-codes these values.
    /// </summary>
    [Serializable]
    public class ProgressionBalance
    {
        public const int AttributeCount = 12;

        [Header("Character levels")]
        [Tooltip("Initial maximum character level. Raising it later never invalidates earned XP (XP above the cap is kept).")]
        public int levelCap = 120;
        public int attributePointsPerLevel = 5;
        public int talentPointsPerLevel = 1;
        [Tooltip("Cumulative XP anchors (level -> total XP). The curve between anchors is a monotonic geometric interpolation of the XP per level.")]
        public int[] xpAnchorLevels = { 1, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100, 110, 120 };
        public long[] xpAnchorTotals = { 0L, 1500L, 12000L, 50000L, 175000L, 500000L, 1500000L, 4000000L, 10000000L, 25000000L, 75000000L, 200000000L, 500000000L };
        [Tooltip("XP needed to go from level 1 to 2 (starts the interpolation).")]
        public double firstLevelXp = 60d;
        [Tooltip("XP per level above the last anchor grows by this factor per level (used only if the level cap is raised).")]
        public double xpTailGrowth = 1.06d;

        [Header("Attributes (per point)")]
        [Tooltip("Index = AttributeId. Power +1.5% damage, Vitality +5 health, Defense +2 rating, Agility +0.5% move speed, Dexterity +0.75% attack speed, Precision +0.25 pp crit chance, Ferocity +1.5 pp crit multiplier, Luck +1% rarity weighting bonus, Fortune +2% combat money, Intelligence +1% character XP, Engineering +1.5% automation production, Recovery +0.1 health/s.")]
        public double[] attributePerPoint = { 0.015d, 5d, 2d, 0.005d, 0.0075d, 0.0025d, 0.015d, 0.01d, 0.02d, 0.01d, 0.015d, 0.1d };

        [Header("Critical hits")]
        public double baseCritChance = 0.05d;
        public double baseCritMultiplier = 1.5d;
        public double critChanceCap = 1d;
        [Tooltip("Safety ceiling for the critical damage multiplier (stops runaway values; large numbers are fine, infinity is not).")]
        public double critMultiplierCap = 50d;

        [Header("Defense")]
        [Tooltip("Damage reduction = Defense / (Defense + constant).")]
        public double defenseConstant = 100d;
        public double maxDamageReduction = 0.8d;

        [Header("Caps and diminishing returns")]
        [Tooltip("Movement speed multiplier: linear up to this value, then diminishing towards start + range.")]
        public double moveSpeedSoftStart = 1.5d;
        public double moveSpeedSoftRange = 1.0d;
        public double attackSpeedSoftStart = 2.0d;
        public double attackSpeedSoftRange = 2.0d;
        [Tooltip("Absolute ceiling for shots per second of the player's weapon (performance and sanity).")]
        public double maxShotsPerSecond = 60d;
        [Tooltip("Health regeneration can never exceed this fraction of maximum health per second.")]
        public double regenMaxFractionPerSecond = 0.2d;
        [Tooltip("Rarity weighting bonus B is softened to B / (1 + B / softCap), so it approaches the soft cap but never exceeds it.")]
        public double rarityBonusSoftCap = 2d;
        public double trainingDiscountCap = 0.25d;
        [Tooltip("Hard ceiling for any multiplier-type stat (money, XP, production ...): keeps numbers finite.")]
        public double generalMultiplierCap = 1e12d;

        [Header("Respec (money)")]
        public double attributeRespecBase = 250d;
        public double talentRespecBase = 500d;
        [Tooltip("Cost = base x level ^ exponent. Does NOT grow with every respec.")]
        public double respecCostExponent = 2d;
        [Tooltip("Characters at or below this level can respec for free (early experimentation).")]
        public int freeRespecUntilLevel = 5;

        [Header("Skills")]
        public int skillLevelCap = 120;
        [Tooltip("Global multiplier on all skill XP gains (for balancing).")]
        public double skillXpGlobalMultiplier = 1d;

        [Header("Skill XP sources")]
        [Tooltip("Combat / weapon mastery XP for removing one whole enemy's health (XP follows the share of the enemy's health removed, never overkill).")]
        public double combatXpPerEnemy = 10d;
        public double masteryXpPerEnemy = 10d;
        public double slayerXpPerKill = 5d;
        public double enduranceXpPerSecond = 1d;
        [Tooltip("Defense XP for taking damage equal to the whole maximum health.")]
        public double defenseXpPerMaxHealth = 100d;
        public double agilityXpPerMetre = 0.2d;
        public double recoveryXpPerMaxHealth = 100d;
        public double tradingXpPerSale = 10d;
        [Tooltip("Phase 8: Arena Mastery skill XP per point of arena mastery XP earned.")]
        public double arenaMasterySkillXpPerMasteryXp = 1d;
        [Tooltip("Phase 8: Boss Hunting skill XP for a defeated miniboss (completed boss encounters grant their own amounts).")]
        public double bossHuntingMinibossXp = 20d;
        [Tooltip("Extra Trading XP multiplier per rarity step of the sold item (1 + factor x rarity index).")]
        public double tradingRarityFactor = 0.5d;
        public double engineeringXpPerProductiveSecond = 0.2d;
        public double roboticsXpPerRobotSecond = 0.05d;
        [Tooltip("Offline automation skill XP uses the same settled offline seconds, multiplied by this.")]
        public double offlineSkillXpEfficiency = 1d;
        [Tooltip("Seconds after dealing or taking damage during which the player counts as 'in combat' (Endurance).")]
        public float engagedSeconds = 5f;
        [Tooltip("Enemies must be this close (metres) for Endurance XP.")]

        public double AttributePerPoint(AttributeId id)
        {
            int i = (int)id;
            return attributePerPoint != null && i >= 0 && i < attributePerPoint.Length ? attributePerPoint[i] : 0d;
        }

        /// <summary>Repairs invalid values (wrong array sizes, non-monotonic anchors, NaN) so a bad asset can never break progression.</summary>
        public void Validate()
        {
            levelCap = Math.Max(2, levelCap);
            attributePointsPerLevel = Math.Max(0, attributePointsPerLevel);
            talentPointsPerLevel = Math.Max(0, talentPointsPerLevel);
            skillLevelCap = Math.Max(1, skillLevelCap);
            if (attributePerPoint == null || attributePerPoint.Length != AttributeCount) attributePerPoint = new ProgressionBalance().attributePerPoint;
            for (int i = 0; i < attributePerPoint.Length; i++) if (double.IsNaN(attributePerPoint[i]) || double.IsInfinity(attributePerPoint[i])) attributePerPoint[i] = 0d;

            bool anchorsOk = xpAnchorLevels != null && xpAnchorTotals != null && xpAnchorLevels.Length == xpAnchorTotals.Length && xpAnchorLevels.Length >= 2 && xpAnchorLevels[0] == 1 && xpAnchorTotals[0] == 0L;
            for (int i = 1; anchorsOk && i < xpAnchorLevels.Length; i++)
                if (xpAnchorLevels[i] <= xpAnchorLevels[i - 1] || xpAnchorTotals[i] <= xpAnchorTotals[i - 1]) anchorsOk = false;
            if (!anchorsOk)
            {
                var d = new ProgressionBalance();
                xpAnchorLevels = d.xpAnchorLevels; xpAnchorTotals = d.xpAnchorTotals;
            }
            if (!(firstLevelXp >= 1d)) firstLevelXp = 60d;
            if (!(xpTailGrowth >= 1d)) xpTailGrowth = 1.06d;
            if (!(defenseConstant > 0d)) defenseConstant = 100d;
            maxDamageReduction = Math.Min(0.99d, Math.Max(0d, maxDamageReduction));
            critChanceCap = Math.Min(1d, Math.Max(0d, critChanceCap));
            if (!(critMultiplierCap >= 1d)) critMultiplierCap = 50d;
            if (!(maxShotsPerSecond > 0d)) maxShotsPerSecond = 60d;
            if (!(rarityBonusSoftCap > 0d)) rarityBonusSoftCap = 2d;
            if (!(generalMultiplierCap >= 1d)) generalMultiplierCap = 1e12d;
            if (!(skillXpGlobalMultiplier >= 0d)) skillXpGlobalMultiplier = 1d;
        }
    }

    /// <summary>Optional asset (Assets > Create > Infinity Forge > Progression Config; place it at Resources/ProgressionConfig). Empty project = built-in defaults.</summary>
    [CreateAssetMenu(fileName = "ProgressionConfig", menuName = "Infinity Forge/Progression Config")]
    public class ProgressionConfig : ScriptableObject
    {
        public ProgressionBalance balance = new ProgressionBalance();
        private void OnValidate() { if (balance != null) balance.Validate(); }
    }

    /// <summary>The balance currently in force. Defaults unless a ProgressionConfig asset is found in Resources (looked up once).</summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class BalanceRuntime
    {
        private static ProgressionBalance current;
        private static bool resolved;

        public static ProgressionBalance Current
        {
            get
            {
                if (current == null)
                {
                    if (!resolved)
                    {
                        resolved = true;
                        ProgressionConfig asset = Application.isPlaying ? Resources.Load<ProgressionConfig>("ProgressionConfig") : null;
                        if (asset != null && asset.balance != null) current = asset.balance;
                    }
                    if (current == null) current = new ProgressionBalance();
                    current.Validate();
                }
                return current;
            }
        }

        /// <summary>Tests and dev tools: swap the balance (null = back to defaults/asset).</summary>
        public static void SetForTest(ProgressionBalance balance)
        {
            current = balance;
            resolved = balance != null;
            if (balance != null) balance.Validate();
        }
    }
}
