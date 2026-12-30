#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace InfinityForge.Progression
{
    /// <summary>
    /// DEVELOPER TOOL (Phase 7 balancing): evaluates complete characters (attributes + skills + talents + training + a representative weapon) at chosen levels
    /// with the REAL rules (stat engine, talent catalog, skill catalog), and compares specialised builds. Also contains the illustrative arena farming simulator.
    /// Everything here uses private objects; it never touches the live game or any save. All inputs marked ASSUMPTION are examples, not measured results.
    /// </summary>
    public static class ProgressionSimulator
    {
        public static readonly int[] Levels = { 1, 10, 25, 50, 75, 100, 120 };

        /// <summary>ASSUMPTIONS used for every example. Change them and re-run the report.</summary>
        public sealed class Assumptions
        {
            public double skillLevelRatio = 0.8;       // active skills are at this fraction of the character level (focus skills: 1.0)
            public double damageTrainingRatio = 0.5;   // Damage Training level = character level x this
            public double rapidFireRatio = 0.25;       // Rapid Fire level = character level x this
            public double trainingBonusPerLevel = 0.05; // from the existing training definitions
            // representative equipped weapon per level (damage, shots/s): ILLUSTRATIVE
            public double[] weaponDamage = { 10, 25, 90, 700, 5000, 40000, 150000 };
            public double[] weaponRate = { 4, 4.5, 5, 6, 7, 8, 9 };
        }

        public sealed class Build
        {
            public string name, focus;
            public (AttributeId id, int share)[] attributes;          // allocation order; share = percent of the EARNED points (the last entry also takes what is left)
            public TalentBranch[] branches;                           // talent branches in priority order
            public string[] focusSkills;                              // skills at the character's level (others at skillLevelRatio)
        }

        public struct Result
        {
            public string build; public int level;
            public double damage, rate, dps, expectedDps, crit, critMult, maxHealth, defense, reduction, ehp, regen, moveSpeed;
            public double money, characterXp, skillXp, sell, dropChance, rarityBonus, legendaryOrBetter, production, robotFireRate, robotAccuracy, targetRewards;
            public int attrPoints, talentPoints, talentRanks;
        }

        private sealed class FixedProvider : IBonusProvider
        {
            public readonly List<StatBonus> list = new List<StatBonus>();
            public void Collect(List<StatBonus> into) { into.AddRange(list); }
        }

        public static List<Build> Builds()
        {
            return new List<Build>
            {
                new Build { name = "Balanced", focus = "everything", attributes = new[] { (AttributeId.Power, 50), (AttributeId.Vitality, 50) },
                    branches = new[] { TalentBranch.Combat, TalentBranch.Survival, TalentBranch.Economy }, focusSkills = new string[0] },
                new Build { name = "Max damage", focus = "weapon damage", attributes = new[] { (AttributeId.Power, 100) },
                    branches = new[] { TalentBranch.Combat, TalentBranch.Survival }, focusSkills = new[] { "combat" } },
                new Build { name = "Crit", focus = "critical hits", attributes = new[] { (AttributeId.Precision, 35), (AttributeId.Ferocity, 65) },
                    branches = new[] { TalentBranch.Combat, TalentBranch.Survival }, focusSkills = new[] { "combat" } },
                new Build { name = "Attack speed", focus = "attack speed", attributes = new[] { (AttributeId.Dexterity, 100) },
                    branches = new[] { TalentBranch.Combat, TalentBranch.Survival }, focusSkills = new[] { "combat" } },
                new Build { name = "Survival", focus = "effective health", attributes = new[] { (AttributeId.Vitality, 35), (AttributeId.Defense, 35), (AttributeId.Recovery, 30) },
                    branches = new[] { TalentBranch.Survival, TalentBranch.Combat }, focusSkills = new[] { "endurance", "defense", "recovery" } },
                new Build { name = "Movement", focus = "movement speed", attributes = new[] { (AttributeId.Agility, 100) },
                    branches = new[] { TalentBranch.Survival, TalentBranch.Combat }, focusSkills = new[] { "agility" } },
                new Build { name = "Money", focus = "combat money", attributes = new[] { (AttributeId.Fortune, 100) },
                    branches = new[] { TalentBranch.Economy, TalentBranch.Combat }, focusSkills = new[] { "slayer", "trading" } },
                new Build { name = "Automation", focus = "facility production", attributes = new[] { (AttributeId.Engineering, 100) },
                    branches = new[] { TalentBranch.Automation, TalentBranch.Economy }, focusSkills = new[] { "engineering", "robotics" } },
                new Build { name = "Loot", focus = "rarity and XP", attributes = new[] { (AttributeId.Luck, 50), (AttributeId.Intelligence, 50) },
                    branches = new[] { TalentBranch.Discovery, TalentBranch.Combat }, focusSkills = new string[0] },
            };
        }

        public static Result Evaluate(Build build, int level, Assumptions a, double gearHealth = 0d, double gearDefense = 0d, double weaponDamage = -1d, double weaponRate = -1d)
        {
            ProgressionBalance bal = BalanceRuntime.Current;
            int lvl = level;
            int index = Array.IndexOf(Levels, level);
            if (index < 0) index = Math.Min(Levels.Length - 1, Math.Max(0, Array.FindLastIndex(Levels, x => x <= level)));

            // attributes
            var attrs = new AttributeAllocation(() => lvl, () => bal);
            int earned = attrs.Earned;
            foreach (var (id, share) in build.attributes) attrs.AddPending(id, share >= 100 ? int.MaxValue : (int)Math.Round(earned * share / 100d));
            attrs.AddPending(build.attributes[build.attributes.Length - 1].id, int.MaxValue);   // no point stays unspent
            attrs.ConfirmPending();

            // talents: greedy, cheapest tier first, inside the preferred branches in order (prerequisites are enforced by the real rules)
            var talents = new TalentState(() => lvl, () => bal);
            foreach (TalentBranch br in build.branches)
            {
                bool progress = true;
                while (progress)
                {
                    progress = false;
                    TalentDefinition pick = null;
                    foreach (TalentDefinition d in TalentCatalog.All)
                    {
                        if (d.Branch != br || talents.WhyNotAdd(d) != null) continue;
                        if (pick == null || d.Tier < pick.Tier || (d.Tier == pick.Tier && d.Column < pick.Column)) pick = d;
                    }
                    if (pick != null && talents.AddPending(pick.Id)) progress = true;
                }
            }
            int ranks = 0; foreach (TalentDefinition d in TalentCatalog.All) ranks += talents.PendingRank(d.Id);
            talents.ConfirmPending();

            // skills
            var skills = new SkillState(() => bal);
            foreach (SkillDefinition d in SkillCatalog.All)
            {
                if (!d.Active) continue;
                bool focus = Array.IndexOf(build.focusSkills, d.Id) >= 0;
                int sl = (int)Math.Round(Math.Min(bal.skillLevelCap, level * (focus ? 1.0 : a.skillLevelRatio)));
                if (level > 1) skills.SetLevel(d.Id, Math.Max(1, sl));
            }

            // training
            var training = new FixedProvider();
            double dmgTraining = Math.Floor(level * a.damageTrainingRatio) * a.trainingBonusPerLevel;
            double rateTraining = Math.Floor(level * a.rapidFireRatio) * a.trainingBonusPerLevel;
            if (dmgTraining > 0d) training.list.Add(new StatBonus(StatId.WeaponDamage, BonusKind.Additive, dmgTraining, BonusSource.Training, "Damage Training"));
            if (rateTraining > 0d) training.list.Add(new StatBonus(StatId.AttackSpeed, BonusKind.Additive, rateTraining, BonusSource.Training, "Rapid Fire"));

            var engine = new StatEngine { BalanceSource = () => bal };
            engine.Bases.maxHealth = 100d;
            if (gearHealth > 0d || gearDefense > 0d)
            {
                var gear = new FixedProvider();      // Phase 11: flat armour contribution supplied by the progression model (real gear formulas live in GearMath)
                if (gearHealth > 0d) gear.list.Add(new StatBonus(StatId.MaxHealth, BonusKind.Flat, gearHealth, BonusSource.Armor, "Armour"));
                if (gearDefense > 0d) gear.list.Add(new StatBonus(StatId.Defense, BonusKind.Flat, gearDefense, BonusSource.Armor, "Armour"));
                engine.AddProvider(gear);
            }
            engine.AddProvider(attrs); engine.AddProvider(training); engine.AddProvider(skills); engine.AddProvider(talents);

            const int cat = -1;
            double wd = weaponDamage >= 0d ? weaponDamage : a.weaponDamage[index], wr = weaponRate >= 0d ? weaponRate : a.weaponRate[index];
            var r = new Result { build = build.name, level = level };
            r.damage = wd * engine.Get(StatId.WeaponDamage, cat);
            r.rate = Math.Min(wr * engine.Get(StatId.AttackSpeed, cat), bal.maxShotsPerSecond);
            r.dps = r.damage * r.rate;
            r.crit = engine.Get(StatId.CritChance, cat); r.critMult = engine.Get(StatId.CritDamage, cat);
            r.expectedDps = r.dps * StatMath.ExpectedCritFactor(r.crit, r.critMult);
            r.maxHealth = engine.Get(StatId.MaxHealth, cat); r.defense = engine.Get(StatId.Defense, cat);
            r.reduction = StatMath.DamageReduction(r.defense, bal.defenseConstant, bal.maxDamageReduction);
            r.ehp = StatMath.EffectiveHealth(r.maxHealth, r.reduction);
            r.regen = engine.Get(StatId.HealthRegen, cat); r.moveSpeed = engine.Get(StatId.MoveSpeed, cat);
            r.money = engine.Get(StatId.CombatMoney, cat); r.characterXp = engine.Get(StatId.CharacterXp, cat); r.skillXp = engine.Get(StatId.SkillXp, cat);
            r.sell = engine.Get(StatId.SellValue, cat); r.dropChance = engine.Get(StatId.EquipmentDropChance, cat);
            r.rarityBonus = engine.Get(StatId.RarityWeighting, cat);
            double[] w = new double[7], p = new double[7];
            StatMath.AdjustedWeights(ProgressionRuntime.RarityWeights, r.rarityBonus, bal.rarityBonusSoftCap, w); StatMath.Normalize(w, p);
            r.legendaryOrBetter = p[4] + p[5] + p[6];
            r.production = engine.Get(StatId.AutomationProduction, cat);
            r.robotFireRate = engine.Get(StatId.RobotFireRate, cat); r.robotAccuracy = engine.Get(StatId.RobotAccuracy, cat); r.targetRewards = engine.Get(StatId.TargetRewards, cat);
            r.attrPoints = attrs.TotalAllocated; r.talentPoints = talents.SpentConfirmed; r.talentRanks = ranks;
            return r;
        }

        private static string N(double v) => InfinityForge.Utilities.NumberFormatter.Format(v);
        private static string P(double v) => (v * 100d).ToString("0.##", CultureInfo.InvariantCulture) + "%";

        public static string BuildReport(Assumptions a = null)
        {
            a = a ?? new Assumptions();
            var sb = new StringBuilder();
            var builds = Builds();
            sb.AppendLine("PHASE 7 BALANCING REPORT (calculated with the real rules; weapon, training and skill levels are ASSUMPTIONS, not measured play)");
            sb.AppendLine($"Assumptions: skills at {a.skillLevelRatio:P0} of character level (focus skills 100%), Damage Training level = level x {a.damageTrainingRatio}, Rapid Fire level = level x {a.rapidFireRatio}.");
            sb.AppendLine("Reference weapon (damage/shots per s) per level: " + string.Join(", ", Array.ConvertAll(Levels, l => $"L{l}: {N(a.weaponDamage[Array.IndexOf(Levels, l)])}/{a.weaponRate[Array.IndexOf(Levels, l)]}")));
            sb.AppendLine();

            var all = new List<Result>();
            foreach (int level in Levels)
            {
                sb.AppendLine($"=== Level {level} ===");
                sb.AppendLine("Build          | dmg/hit | shots/s | exp.DPS  | crit%  | critX | maxHP   | DR%   | EHP      | regen/s | move x | money x | XP x  | Leg+%  | prod x | pts a/t");
                Result balanced = default;
                var rows = new List<Result>();
                foreach (Build b in builds)
                {
                    Result r = Evaluate(b, level, a);
                    rows.Add(r); all.Add(r);
                    if (b.name == "Balanced") balanced = r;
                    sb.AppendLine($"{b.name,-14} | {N(r.damage),7} | {r.rate,7:0.00} | {N(r.expectedDps),8} | {r.crit * 100d,6:0.0} | {r.critMult,5:0.00} | {N(r.maxHealth),7} | {r.reduction * 100d,5:0.0} | {N(r.ehp),8} | {r.regen,7:0.0} | {r.moveSpeed,6:0.00} | {r.money,7:0.00} | {r.characterXp,5:0.00} | {r.legendaryOrBetter * 100d,6:0.00} | {r.production,6:0.00} | {r.attrPoints}/{r.talentPoints}");
                }
                sb.AppendLine();
                if (level > 1) foreach (string flag in Flags(rows, balanced)) sb.AppendLine("  FLAG: " + flag);
                sb.AppendLine();
            }

            sb.AppendLine("Rarity probabilities by Luck (no other bonus), exact formula w_i x (1 + Beff)^i, Beff = B / (1 + B / " + BalanceRuntime.Current.rarityBonusSoftCap.ToString("0.##", CultureInfo.InvariantCulture) + "):");
            foreach (double bonus in new[] { 0d, 0.1d, 0.5d, 1d, 3d, 5.95d, 20d, 1000d })
            {
                double[] probs = ProgressionRuntime.RarityProbabilities(bonus);
                var parts = new List<string>();
                string[] names = { "Com", "Unc", "Rare", "Epic", "Leg", "Myth", "Div" };
                for (int i = 0; i < probs.Length; i++) parts.Add(names[i] + " " + (probs[i] * 100d).ToString("0.####", CultureInfo.InvariantCulture) + "%");
                sb.AppendLine($"  B = {bonus,7:0.##}: {string.Join("  ", parts)}");
            }
            sb.AppendLine("  (B = 5.95 is 595 Luck points, every attribute point in Luck at level 120, before talents.)");
            return sb.ToString();
        }

        /// <summary>Warnings for broken or pointless combinations at one level.</summary>
        private static List<string> Flags(List<Result> rows, Result balanced)
        {
            var flags = new List<string>();
            foreach (Result r in rows)
            {
                if (double.IsNaN(r.expectedDps) || double.IsInfinity(r.expectedDps) || double.IsNaN(r.ehp) || double.IsInfinity(r.ehp)) flags.Add(r.build + ": a value is not finite (BROKEN).");
                if (r.build == "Balanced") continue;
                switch (r.build)
                {
                    case "Max damage": if (r.expectedDps < balanced.expectedDps * 1.25) flags.Add("Max damage build is under 25% better than Balanced in DPS (insignificant specialisation)."); break;
                    case "Crit": if (r.expectedDps < balanced.expectedDps * 1.0) flags.Add("Crit build is worse than Balanced in expected DPS (crit is not worth it here)."); break;
                    case "Attack speed": if (r.expectedDps < balanced.expectedDps * 1.0) flags.Add("Attack speed build is worse than Balanced (diminishing returns bite early)."); break;
                    case "Survival": if (r.ehp < balanced.ehp * 1.5) flags.Add("Survival build has under 1.5x the Balanced effective health (insignificant)."); if (r.reduction >= 0.8 - 1e-6) flags.Add("Survival build hits the 80% damage reduction cap (extra Defense is wasted)."); break;
                    case "Movement": if (r.moveSpeed < balanced.moveSpeed * 1.2) flags.Add("Movement build is under 20% faster than Balanced (diminishing returns)."); break;
                    case "Money": if (r.money < balanced.money * 1.5) flags.Add("Money build earns under 1.5x combat money of Balanced (insignificant)."); break;
                    case "Automation": if (r.production < balanced.production * 1.5) flags.Add("Automation build under 1.5x production of Balanced (insignificant)."); break;
                    case "Loot": if (r.legendaryOrBetter < balanced.legendaryOrBetter * 1.5) flags.Add("Loot build gives under 1.5x the chance of Legendary or better (insignificant)."); break;
                }
                if (r.crit >= 1d - 1e-9 && r.build != "Crit") flags.Add(r.build + ": critical chance is capped.");
            }
            return flags;
        }

        // ------------------------------------------------------------------ illustrative arena farming simulator

        /// <summary>Hypothetical arenas (health, damage per hit, money per enemy). Arena 1 and 8 follow the director's illustrative table; 2 to 7 are a geometric interpolation: EDIT HERE with the real rows. NOT the game's real arenas.</summary>
        public static double[][] Arenas()
        {
            var rows = new double[8][];
            double hp0 = 100, hp1 = 500000, d0 = 5, d1 = 3000, m0 = 10, m1 = 15000;
            for (int i = 0; i < 8; i++)
            {
                double t = i / 7d;
                rows[i] = new[] { hp0 * Math.Pow(hp1 / hp0, t), d0 * Math.Pow(d1 / d0, t), m0 * Math.Pow(m1 / m0, t) };
            }
            return rows;
        }

        /// <summary>Money per second in a hypothetical arena. Not measured: all inputs are examples.</summary>
        public static double MoneyPerSecond(double expectedDps, double accuracy, double enemyHealth, double moneyPerEnemy, double moneyMultiplier,
            double travelSecondsPerKill, double maxKillsPerSecond)
        {
            double timeToKill = enemyHealth / Math.Max(1e-9, expectedDps * accuracy);
            double cycle = timeToKill + travelSecondsPerKill;
            double kills = Math.Min(1d / cycle, maxKillsPerSecond);
            return kills * moneyPerEnemy * moneyMultiplier;
        }

        public static string ArenaReport(Assumptions a = null, double accuracy = 0.8, double travelSeconds = 1.5, double maxKillsPerSecond = 2d)
        {
            a = a ?? new Assumptions();
            var sb = new StringBuilder();
            double[][] arenas = Arenas();
            sb.AppendLine("ILLUSTRATIVE ARENA FARMING SIMULATOR (hypothetical enemies, NOT measured, NOT the game's arenas)");
            sb.AppendLine($"Assumptions: accuracy {accuracy:P0}, travel/search {travelSeconds}s per kill, at most {maxKillsPerSecond} kills/s available, enemy health fixed per arena (never scaled to the player).");
            sb.AppendLine("Arena | enemy HP | dmg/hit | money/enemy   (arenas 2-7 are interpolated)");
            for (int i = 0; i < arenas.Length; i++) sb.AppendLine($"  {i + 1}   | {N(arenas[i][0]),8} | {N(arenas[i][1]),7} | {N(arenas[i][2])}");
            sb.AppendLine();
            Build balanced = Builds()[0];
            foreach (int level in new[] { 10, 25, 50, 75, 100, 120 })
            {
                Result r = Evaluate(balanced, level, a);
                sb.Append($"Level {level,3} (Balanced, expected DPS {N(r.expectedDps)}): money/s per arena ->");
                int best = 0; double bestValue = -1d;
                for (int i = 0; i < arenas.Length; i++)
                {
                    double m = MoneyPerSecond(r.expectedDps, accuracy, arenas[i][0], arenas[i][2], r.money, travelSeconds, maxKillsPerSecond);
                    sb.Append($"  A{i + 1}:{N(m)}");
                    if (m > bestValue) { bestValue = m; best = i; }
                }
                bool survives = r.ehp > arenas[best][1] * 10d;
                sb.AppendLine($"   BEST: arena {best + 1}{(survives ? "" : " (but the arena's hits are dangerous for this character)")}");
            }
            sb.AppendLine();
            sb.AppendLine("Reading: when expected DPS is low, the weakest enemies (arena 1) pay the most per second because kills there are quick; the best arena moves upward as DPS grows. A strong character that returns to an old arena is limited by enemy availability and travel time, which is why higher arenas must pay far more per kill.");
            return sb.ToString();
        }
    }
}
#endif
