using System;
using System.Collections.Generic;

namespace InfinityForge.World
{
    /// <summary>Stable ids of the permanent arena upgrades. One reusable definition table drives all of them (cost, ranks, effect).</summary>
    public static class UpgradeIds
    {
        public const string Population = "population", Respawn = "respawn_speed", Elite = "elite_frequency", Rare = "rare_frequency", Reward = "reward", Loot = "loot", Experience = "experience";
    }

    public sealed class UpgradeDef
    {
        public string id, name, description, icon;
        public int fixedMaxRanks;                  // 0 = computed (population)
        public double costFactor, lastRankMultiplier;
        public double perRank;                     // effect per rank (meaning depends on the id, see ArenaRules)
        public string unit;
    }

    /// <summary>Global tuning shared by every arena. Code defaults; documented in Docs/PHASE8_WORLD.md.</summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class WorldTuning
    {
        public static int PopulationStep = 5;
        /// <summary>Technical safety limit on simultaneous enemies (normal-population budget). NOT a verified performance target: see PERFORMANCE_BASELINE.md.</summary>
        public static int TechnicalPopulationLimit = 400;
        public static float MinRespawnSeconds = 0.25f;
        public static double BaseEliteChance = 0.04, EliteChanceCap = 0.15, BaseRareChance = 0.005, RareChanceCap = 0.02;
        public static int MaxElitesPerTenPopulation = 2, MaxRaresAlive = 2, MaxMinibossesAlive = 1;
        public static float RareCooldownSeconds = 45f, MinibossCooldownSeconds = 240f;
        public static double MinibossChancePerSpawn = 0.004;
        public static int MasteryCap = 120;
        public static double MasteryBaseXp = 50d, MasteryGrowth = 1.06d;
        public static double MasteryLevelBonus = 0.002, MasteryMilestoneBonus = 0.02;
        public static int MasteryMilestoneEvery = 10;
        public static double BossHuntingDamagePerLevel = 0.004, BossHuntingMilestoneUnit = 0.03;
    }

    /// <summary>The pure formulas of Phase 8 (no scene, no statics beyond the tuning above). Everything the UI previews and the tests check goes through here.</summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class ArenaRules
    {
        private static UpgradeDef[] upgrades;
        public static UpgradeDef[] Upgrades
        {
            get
            {
                if (upgrades == null) upgrades = new[]
                {
                    new UpgradeDef { id = UpgradeIds.Population, name = "Enemy Population", icon = "target", fixedMaxRanks = 0, costFactor = 1.0, lastRankMultiplier = 1000, perRank = 5, unit = "enemies",
                        description = "Raises the number of enemies you may choose to fight at once in this arena." },
                    new UpgradeDef { id = UpgradeIds.Respawn, name = "Respawn Speed", icon = "speed", fixedMaxRanks = 20, costFactor = 1.2, lastRankMultiplier = 400, perRank = 0.03, unit = "shorter delay",
                        description = "Defeated enemies are replaced sooner. There is always a minimum delay." },
                    new UpgradeDef { id = UpgradeIds.Elite, name = "Elite Frequency", icon = "star", fixedMaxRanks = 10, costFactor = 2.0, lastRankMultiplier = 150, perRank = 0.15, unit = "more elites",
                        description = "Elite enemies appear more often (they pay much more)." },
                    new UpgradeDef { id = UpgradeIds.Rare, name = "Rare Frequency", icon = "clover", fixedMaxRanks = 10, costFactor = 3.0, lastRankMultiplier = 150, perRank = 0.12, unit = "more rares",
                        description = "Rare enemies appear more often. They stay rare." },
                    new UpgradeDef { id = UpgradeIds.Reward, name = "Reward Enhancement", icon = "coin", fixedMaxRanks = 25, costFactor = 2.0, lastRankMultiplier = 600, perRank = 0.04, unit = "combat money",
                        description = "More combat money from every enemy in this arena." },
                    new UpgradeDef { id = UpgradeIds.Loot, name = "Loot Enhancement", icon = "chest", fixedMaxRanks = 20, costFactor = 2.0, lastRankMultiplier = 600, perRank = 0.05, unit = "equipment drop chance",
                        description = "Enemies in this arena drop equipment more often." },
                    new UpgradeDef { id = UpgradeIds.Experience, name = "Experience Enhancement", icon = "star", fixedMaxRanks = 25, costFactor = 1.5, lastRankMultiplier = 600, perRank = 0.04, unit = "character XP",
                        description = "More character XP from every enemy in this arena." },
                };
                return upgrades;
            }
        }

        public static bool TryUpgrade(string id, out UpgradeDef def)
        {
            def = null;
            UpgradeDef[] all = Upgrades;
            for (int i = 0; i < all.Length; i++) if (all[i].id == id) { def = all[i]; return true; }
            return false;
        }

        public static int MaxRanks(UpgradeDef def, ArenaData arena)
        {
            if (def.id == UpgradeIds.Population)
            {
                int cap = Math.Min(arena.maxPopulation, WorldTuning.TechnicalPopulationLimit);
                return Math.Max(0, (cap - arena.startPopulation) / Math.Max(1, WorldTuning.PopulationStep));
            }
            return def.fixedMaxRanks;
        }

        /// <summary>Cost of buying the NEXT rank when <paramref name="rank"/> ranks are owned. Geometric: the last rank costs lastRankMultiplier x the first.</summary>
        public static double Cost(UpgradeDef def, ArenaData arena, int rank)
        {
            int n = MaxRanks(def, arena);
            double first = arena.CostUnit * def.costFactor;
            if (n <= 1) return Math.Round(first);
            double growth = Math.Pow(def.lastRankMultiplier, 1d / (n - 1));
            return Math.Round(first * Math.Pow(growth, Math.Max(0, rank)));
        }

        public static double TotalCost(UpgradeDef def, ArenaData arena)
        {
            double t = 0d; int n = MaxRanks(def, arena);
            for (int r = 0; r < n; r++) t += Cost(def, arena, r);
            return t;
        }

        // ---- effects of owned ranks ----
        public static int Capacity(ArenaData a, int populationRanks)
        {
            int cap = a.startPopulation + Math.Max(0, populationRanks) * WorldTuning.PopulationStep;
            return Math.Min(Math.Min(cap, a.maxPopulation), WorldTuning.TechnicalPopulationLimit);
        }
        public static float RespawnSeconds(ArenaData a, int ranks) { return Math.Max(WorldTuning.MinRespawnSeconds, (float)(a.respawnSeconds * (1d - 0.03d * Math.Max(0, ranks)))); }
        public static double EliteChance(int ranks) { return Math.Min(WorldTuning.EliteChanceCap, WorldTuning.BaseEliteChance * (1d + 0.15d * Math.Max(0, ranks))); }
        public static double RareChance(int ranks) { return Math.Min(WorldTuning.RareChanceCap, WorldTuning.BaseRareChance * (1d + 0.12d * Math.Max(0, ranks))); }
        public static double RewardBonus(int ranks) { return 0.04d * Math.Max(0, ranks); }
        public static double LootBonus(int ranks) { return 0.05d * Math.Max(0, ranks); }
        public static double XpBonus(int ranks) { return 0.04d * Math.Max(0, ranks); }

        /// <summary>Current and projected effect text value for an upgrade (used by the before/after previews).</summary>
        public static double EffectValue(UpgradeDef def, ArenaData a, int ranks)
        {
            switch (def.id)
            {
                case UpgradeIds.Population: return Capacity(a, ranks);
                case UpgradeIds.Respawn: return RespawnSeconds(a, ranks);
                case UpgradeIds.Elite: return EliteChance(ranks);
                case UpgradeIds.Rare: return RareChance(ranks);
                case UpgradeIds.Reward: return RewardBonus(ranks);
                case UpgradeIds.Loot: return LootBonus(ranks);
                default: return XpBonus(ranks);
            }
        }

        public static string EffectText(UpgradeDef def, ArenaData a, int ranks)
        {
            double v = EffectValue(def, a, ranks);
            switch (def.id)
            {
                case UpgradeIds.Population: return ((int)v) + " enemies";
                case UpgradeIds.Respawn: return v.ToString("0.00") + " s delay";
                case UpgradeIds.Elite: case UpgradeIds.Rare: return (v * 100d).ToString("0.##") + "% of spawns";
                default: return "+" + (v * 100d).ToString("0.#") + "%";
            }
        }

        // ---- mastery ----
        public static double MasteryXpToNext(int level) { return Math.Round(WorldTuning.MasteryBaseXp * Math.Pow(WorldTuning.MasteryGrowth, Math.Max(0, level - 1))); }

        public static double MasteryCumulative(int level)
        {
            double t = 0d;
            for (int l = 1; l < Math.Min(level, WorldTuning.MasteryCap); l++) t += MasteryXpToNext(l);
            return t;
        }

        public static int MasteryLevel(double xp)
        {
            int level = 1; double need = 0d;
            while (level < WorldTuning.MasteryCap) { need += MasteryXpToNext(level); if (xp < need) break; level++; }
            return level;
        }

        /// <summary>Mastery bonuses: a small amount per level plus a milestone every 10 levels that rotates money, XP and loot.</summary>
        public static void MasteryBonuses(int level, out double money, out double xp, out double loot)
        {
            double per = WorldTuning.MasteryLevelBonus * Math.Max(0, level - 1);
            money = xp = loot = per;
            int every = Math.Max(1, WorldTuning.MasteryMilestoneEvery);
            for (int m = every, i = 0; m <= level && m <= WorldTuning.MasteryCap; m += every, i++)
            {
                switch (i % 3) { case 0: money += WorldTuning.MasteryMilestoneBonus; break; case 1: xp += WorldTuning.MasteryMilestoneBonus; break; default: loot += WorldTuning.MasteryMilestoneBonus; break; }
            }
        }

        public static string MasteryMilestoneText(int milestoneIndex)
        {
            switch (milestoneIndex % 3) { case 0: return "+" + (WorldTuning.MasteryMilestoneBonus * 100d) + "% combat money in this arena"; case 1: return "+" + (WorldTuning.MasteryMilestoneBonus * 100d) + "% character XP in this arena"; default: return "+" + (WorldTuning.MasteryMilestoneBonus * 100d) + "% equipment drop chance in this arena"; }
        }

        // ---- spawn probabilities ----
        /// <summary>Picks a species index from the arena weights, skipping species whose share of the population is already at its limit.</summary>
        public static SpeciesId PickSpecies(ArenaData a, double u, int[] aliveBySpecies, int aliveTotal)
        {
            double total = 0d;
            var w = new double[6];
            for (int i = 0; i < 6; i++)
            {
                SpeciesDef s = Species.All[i];
                double weight = a.speciesWeights[i];
                if (weight > 0d && aliveTotal >= 10)
                {
                    double share = aliveBySpecies[i] * 100d / aliveTotal;
                    if (share >= s.maxShareOfPopulationPercent) weight = 0d;
                }
                w[i] = weight; total += weight;
            }
            if (total <= 0d) return SpeciesId.Swarmer;
            double pick = u * total;
            for (int i = 0; i < 6; i++) { pick -= w[i]; if (pick < 0d && w[i] > 0d) return (SpeciesId)i; }
            return SpeciesId.Swarmer;
        }

        /// <summary>Normalised probabilities of the classification of the next spawn (miniboss is handled separately because it uses its own budget).</summary>
        public static void ClassificationProbabilities(int eliteRanks, int rareRanks, out double normal, out double elite, out double rare)
        {
            rare = RareChance(rareRanks);
            elite = Math.Min(EliteChance(eliteRanks), 1d - rare);
            normal = Math.Max(0d, 1d - elite - rare);
        }

        public static int MaxElitesAlive(int selectedPopulation) { return Math.Max(1, selectedPopulation * WorldTuning.MaxElitesPerTenPopulation / 10); }

        // ---- boss hunting (context bonus, not a global stat) ----
        public static double BossHuntingDamageBonus(int skillLevel)
        {
            double b = WorldTuning.BossHuntingDamagePerLevel * Math.Max(0, skillLevel - 1);
            b += WorldTuning.BossHuntingMilestoneUnit * InfinityForge.Progression.SkillCatalog.MilestoneWeightAt(skillLevel);   // same milestone schedule as every skill
            return b;
        }
    }
}
