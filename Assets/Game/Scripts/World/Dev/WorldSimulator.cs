#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using InfinityForge.Progression;
using UnityEngine;

namespace InfinityForge.World
{
    /// <summary>
    /// DEVELOPER TOOL (Phase 8): the Phase 7 character simulator applied to the REAL arena definitions. It calculates time to kill, survivability, income ceilings, upgrade payback,
    /// population growth, boss fight lengths and equipment scaling for the early / mid / late builds, and FLAGS suspicious numbers. Everything it prints is calculated from
    /// assumptions (the Phase 7 reference weapons, accuracy, travel time); none of it is measured gameplay.
    /// </summary>
    public static class WorldSimulator
    {
        // assumptions (documented in Docs/PHASE8_WORLD.md section "Balancing report")
        public const double Accuracy = 0.8, BaseTravelSeconds = 1.5, BossUptime = 0.6, MaxKillsPerSecond = 3d;

        private static string N(double v) { return InfinityForge.Utilities.NumberFormatter.Format(v); }
        private static string F(double v, string f = "0.##") { return v.ToString(f, CultureInfo.InvariantCulture); }

        /// <summary>Kills per second for a character: limited by killing speed and by how many enemies stand around (denser = shorter search time).</summary>
        public static double KillsPerSecond(double expectedDps, ArenaData a, int population, double ttkOverrideHealth = 0d)
        {
            double hp = ttkOverrideHealth > 0d ? ttkOverrideHealth : a.enemyHealth;
            double ttk = hp / Math.Max(1e-9, expectedDps * Accuracy);
            double travel = BaseTravelSeconds * Math.Sqrt(Math.Max(1d, a.startPopulation) / Math.Max(1d, population));
            double byPlayer = 1d / (ttk + travel);
            double bySupply = population / Math.Max(0.05d, a.respawnSeconds);       // replacement ceiling
            return Math.Min(Math.Min(byPlayer, bySupply), MaxKillsPerSecond);
        }

        public static string BuildReport()
        {
            var sb = new StringBuilder();
            var flags = new List<string>();
            var a0 = new ProgressionSimulator.Assumptions();
            List<ProgressionSimulator.Build> builds = ProgressionSimulator.Builds();
            ProgressionSimulator.Build balanced = builds[0];

            sb.AppendLine("PHASE 8 BALANCING REPORT (calculated from the real arena definitions and the Phase 7 character rules; weapons, accuracy and travel time are ASSUMPTIONS, not measured play)");
            sb.AppendLine($"Assumptions: accuracy {Accuracy:P0}, base search/travel {BaseTravelSeconds}s per kill at the starting population (scales with 1/sqrt(population)), at most {MaxKillsPerSecond} kills/s, boss uptime {BossUptime:P0}.");
            sb.AppendLine();

            // ---- 1. definitions ----
            sb.AppendLine("1. ARENA DEFINITIONS");
            sb.AppendLine("  # | name                | rec.lv | HP       | dmg/hit | $/kill   | XP/kill  | pop start/max | respawn | unlock cost");
            foreach (ArenaData a in WorldCatalog.Arenas)
                sb.AppendLine($"  {a.index + 1} | {a.name,-19} | {a.recommendedLevel,6} | {N(a.enemyHealth),8} | {N(a.enemyDamage),7} | {N(a.moneyPerKill),8} | {N(a.xpPerKill),8} | {a.startPopulation,4}/{a.maxPopulation,-6} | {a.respawnSeconds,5:0.0}s | {N(a.unlockCost)}");
            sb.AppendLine();

            // ---- 2. per build ----
            string[] stages = { "early", "mid", "late" };
            int[] stageLevels = { 10, 50, 100 };
            for (int s = 0; s < 3; s++)
            {
                ProgressionSimulator.Result r = ProgressionSimulator.Evaluate(balanced, stageLevels[s], a0);
                sb.AppendLine($"2.{s + 1} {stages[s].ToUpper()} BUILD (Balanced, level {stageLevels[s]}): expected DPS {N(r.expectedDps)}, effective health {N(r.ehp)}, combat money x{F(r.money)}");
                sb.AppendLine("  arena | time to kill | hits to die | kills/s (start pop) | money/s (start pop) | money/s (max pop) | note");
                foreach (ArenaData a in WorldCatalog.Arenas)
                {
                    double ttk = a.enemyHealth / Math.Max(1e-9, r.expectedDps * Accuracy);
                    double hits = r.ehp / Math.Max(1e-9, a.enemyDamage);
                    double kps0 = KillsPerSecond(r.expectedDps, a, a.startPopulation), kpsMax = KillsPerSecond(r.expectedDps, a, Math.Min(a.maxPopulation, WorldTuning.TechnicalPopulationLimit));
                    string note = hits < 10d ? "DANGEROUS" : ttk > 8d ? "very slow" : ttk < 0.15d ? "trivial" : "";
                    sb.AppendLine($"  {a.index + 1,5} | {F(ttk, "0.00"),12} | {F(hits, "0.#"),11} | {F(kps0, "0.00"),19} | {N(kps0 * a.moneyPerKill * r.money),19} | {N(kpsMax * a.moneyPerKill * r.money),17} | {note}");
                }
                sb.AppendLine();
            }

            // ---- 3. recommended-level checks and flags ----
            sb.AppendLine("3. AT EACH ARENA'S RECOMMENDED LEVEL (Balanced build)");
            double prevIncome = 0d;
            foreach (ArenaData a in WorldCatalog.Arenas)
            {
                ProgressionSimulator.Result r = ProgressionSimulator.Evaluate(balanced, a.recommendedLevel, a0);
                double ttk = a.enemyHealth / Math.Max(1e-9, r.expectedDps * Accuracy);
                double hits = r.ehp / Math.Max(1e-9, a.enemyDamage);
                double kps = KillsPerSecond(r.expectedDps, a, a.startPopulation);
                double income = kps * a.moneyPerKill * r.money;
                string growth = prevIncome > 0d ? "x" + F(income / prevIncome, "0.#") + " vs previous" : "";
                sb.AppendLine($"  {a.name,-19} level {a.recommendedLevel,3}: ttk {F(ttk, "0.00")} s, hits to die {F(hits, "0.#")}, money/s {N(income)} {growth}");
                if (hits < 10d) flags.Add($"{a.name}: too hard at its recommended level (only {F(hits, "0.#")} hits to die).");
                if (ttk > 6d) flags.Add($"{a.name}: kills take {F(ttk, "0.0")} s at the recommended level (too slow).");
                if (ttk < 0.2d) flags.Add($"{a.name}: enemies die in {F(ttk, "0.00")} s at the recommended level (trivial).");
                if (prevIncome > 0d && income / prevIncome > 80d) flags.Add($"{a.name}: income jumps {F(income / prevIncome, "0")}x over the previous arena (too profitable).");
                if (prevIncome > 0d && income / prevIncome < 1.5d) flags.Add($"{a.name}: income barely improves on the previous arena ({F(income / prevIncome, "0.0")}x), so there is little reason to move up.");
                prevIncome = income;
            }
            sb.AppendLine();

            // ---- 4. upgrades ----
            sb.AppendLine("4. UPGRADE COSTS AND PAYBACK (Balanced build at the recommended level, start population; payback = cost of the rank / extra money per second it gives)");
            foreach (ArenaData a in WorldCatalog.Arenas)
            {
                ProgressionSimulator.Result r = ProgressionSimulator.Evaluate(balanced, a.recommendedLevel, a0);
                double kps = KillsPerSecond(r.expectedDps, a, a.startPopulation);
                double income = kps * a.moneyPerKill * r.money;
                sb.AppendLine($"  {a.name} (income {N(income)}/s)");
                foreach (UpgradeDef def in ArenaRules.Upgrades)
                {
                    int n = ArenaRules.MaxRanks(def, a);
                    double first = ArenaRules.Cost(def, a, 0), last = ArenaRules.Cost(def, a, Math.Max(0, n - 1)), total = ArenaRules.TotalCost(def, a);
                    double gainFirst = IncomeGain(def, a, r, 0), gainLast = IncomeGain(def, a, r, Math.Max(0, n - 1));
                    double payFirst = gainFirst > 1e-9 ? first / gainFirst : double.PositiveInfinity, payLast = gainLast > 1e-9 ? last / gainLast : double.PositiveInfinity;
                    sb.AppendLine($"    {def.name,-22} ranks {n,2}  first {N(first),9} (pays back {Hours(payFirst)})  last {N(last),10} (pays back {Hours(payLast)})  all {N(total)}");
                    if (def.id == UpgradeIds.Reward || def.id == UpgradeIds.Experience)
                    {
                        if (payFirst < 120d && def.id == UpgradeIds.Reward) flags.Add($"{a.name}: first Reward rank pays back in {Hours(payFirst)} (cost too low).");
                        if (payLast > 3600d * 400d && def.id == UpgradeIds.Reward) flags.Add($"{a.name}: last Reward rank pays back in {Hours(payLast)} (cost too high to be worth buying).");
                    }
                }
            }
            sb.AppendLine();

            // ---- 5. population growth ----
            sb.AppendLine("5. POPULATION GROWTH (Balanced build at the recommended level; kills per second at start / half / max capacity)");
            foreach (ArenaData a in WorldCatalog.Arenas)
            {
                ProgressionSimulator.Result r = ProgressionSimulator.Evaluate(balanced, a.recommendedLevel, a0);
                int max = Math.Min(a.maxPopulation, WorldTuning.TechnicalPopulationLimit), half = (a.startPopulation + max) / 2;
                double k0 = KillsPerSecond(r.expectedDps, a, a.startPopulation), k1 = KillsPerSecond(r.expectedDps, a, half), k2 = KillsPerSecond(r.expectedDps, a, max);
                sb.AppendLine($"  {a.name,-19}: {F(k0, "0.00")} -> {F(k1, "0.00")} -> {F(k2, "0.00")} kills/s  (x{F(k2 / Math.Max(1e-9, k0), "0.0")} at maximum)");
                if (k2 / Math.Max(1e-9, k0) > 4d) flags.Add($"{a.name}: maximum population multiplies kill rate by {F(k2 / Math.Max(1e-9, k0), "0.0")} (excessive growth).");
            }
            sb.AppendLine();

            // ---- 6. bosses ----
            sb.AppendLine("6. BOSS FIGHTS (time = health / (expected DPS x accuracy x uptime); the design target is about 90 s)");
            foreach (BossData b in BossCatalog.All)
            {
                WorldCatalog.TryArena(b.arenaId, out ArenaData a);
                ProgressionSimulator.Result r = ProgressionSimulator.Evaluate(balanced, a.recommendedLevel, a0);
                double seconds = b.HealthIn(a) / Math.Max(1e-9, r.expectedDps * Accuracy * BossUptime);
                double hits = r.ehp / Math.Max(1e-9, b.DamageIn(a));
                sb.AppendLine($"  {b.name,-20} health {N(b.HealthIn(a))}, hit {N(b.DamageIn(a))}, fight about {F(seconds, "0")} s at level {a.recommendedLevel}, hits to die {F(hits, "0.#")}, first-clear money {N(a.moneyPerKill * b.firstClearMoneyMultiplier)}");
                if (seconds > 300d) flags.Add($"{b.name}: about {F(seconds, "0")} s at the recommended level (too long).");
                if (seconds < 20d) flags.Add($"{b.name}: about {F(seconds, "0")} s at the recommended level (too short).");
            }
            sb.AppendLine();

            // ---- 7. equipment ----
            sb.AppendLine("7. EQUIPMENT SCALING (reference weapon damage per Phase 7 level vs enemy health of the arena whose item levels match)");
            foreach (ArenaData a in WorldCatalog.Arenas)
            {
                double itemFactor = Math.Pow(1.1d, a.itemLevelMax - 1);
                sb.AppendLine($"  {a.name,-19}: item levels {a.itemLevelMin}-{a.itemLevelMax}, top item damage factor x{N(itemFactor)} over level 1");
            }
            sb.AppendLine("  (damage growth is 1.1^(item level - 1), cap level 100)");
            sb.AppendLine();

            sb.AppendLine("7b. FLAGS");
            if (flags.Count == 0) sb.AppendLine("  none raised with these assumptions");
            else foreach (string f in flags) sb.AppendLine("  FLAG: " + f);
            sb.AppendLine();
            sb.AppendLine("Reading: a flag means the formula output looks wrong under the stated assumptions. It is a reason to look, not proof; real balance needs measured play.");
            return sb.ToString();
        }

        private static double IncomeGain(UpgradeDef def, ArenaData a, ProgressionSimulator.Result r, int rank)
        {
            double kps = KillsPerSecond(r.expectedDps, a, a.startPopulation);
            double income = kps * a.moneyPerKill * r.money;
            switch (def.id)
            {
                case UpgradeIds.Reward: return income * 0.04d;
                case UpgradeIds.Population:
                {
                    int cap0 = ArenaRules.Capacity(a, rank), cap1 = ArenaRules.Capacity(a, rank + 1);
                    return (KillsPerSecond(r.expectedDps, a, cap1) - KillsPerSecond(r.expectedDps, a, cap0)) * a.moneyPerKill * r.money;
                }
                case UpgradeIds.Respawn:
                {
                    float d0 = ArenaRules.RespawnSeconds(a, rank), d1 = ArenaRules.RespawnSeconds(a, rank + 1);
                    double k0 = Math.Min(KillsPerSecond(r.expectedDps, a, a.startPopulation), a.startPopulation / Math.Max(0.05d, d0)), k1 = Math.Min(KillsPerSecond(r.expectedDps, a, a.startPopulation), a.startPopulation / Math.Max(0.05d, d1));
                    return Math.Max(0d, (k1 - k0) * a.moneyPerKill * r.money);       // zero while the character, not the respawn timer, is the limit
                }
                case UpgradeIds.Elite: return income * (ArenaRules.EliteChance(rank + 1) - ArenaRules.EliteChance(rank)) * (Classes.Get(Classification.Elite).money - 1d);
                case UpgradeIds.Rare: return income * (ArenaRules.RareChance(rank + 1) - ArenaRules.RareChance(rank)) * (Classes.Get(Classification.Rare).money - 1d);
                default: return 0d;     // loot and XP do not pay money directly; they are not part of the payback estimate
            }
        }

        private static string Hours(double seconds)
        {
            if (double.IsInfinity(seconds)) return "never (no money gain)";
            if (seconds < 120d) return F(seconds, "0") + " s";
            if (seconds < 7200d) return F(seconds / 60d, "0") + " min";
            return F(seconds / 3600d, "0.#") + " h";
        }

        public static string WriteReports()
        {
            string report = BuildReport() + WorldProgressionReport.Build() + ProgressionModel.BuildReport();
            try
            {
                string dir = Path.Combine(Application.persistentDataPath, "ProgressionReports");
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "Phase8_BalancingReport.txt");
                File.WriteAllText(path, report);
                Debug.Log("Phase 8 balancing report written: " + path);
                return "Written to " + path + "\n\n" + report;
            }
            catch (Exception e) { return "Could not write the report: " + e.Message + "\n\n" + report; }
        }
    }
}
#endif
