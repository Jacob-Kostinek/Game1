#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using InfinityForge.Extended;
using InfinityForge.Industry;
using InfinityForge.Progression;
using InfinityForge.Weapons;

namespace InfinityForge.World
{
    /// <summary>
    /// DEVELOPER TOOL (Phase 11): a time-stepped, seeded progression MODEL from a fresh character to 1,000 hours for five play strategies. It is a mathematical
    /// estimate, NOT playtesting. Uses the REAL definitions and formulas where they exist: character XP curve, stat engine (attributes, skills, talents) via
    /// ProgressionSimulator.Evaluate, arena definitions and unlock costs, weapon item-level/rarity/roll tables, enhancement costs and damage, gear formulas
    /// (GearMath, GearConfig), rarity weights. ASSUMED (documented in the report header): kills per minute, how much of the time is spent fighting, the share of income
    /// spent per sink, passive production and pet contributions, equipment acquisition as expected best-of-N drops. It reads only definitions and never touches a save.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ProgressionModel
    {
        public static readonly double[] CheckpointHours = { 0.25, 0.5, 1, 5, 10, 25, 50, 100, 250, 500, 750, 1000 };

        public sealed class Assumptions
        {
            public double accuracy = 0.8, baseTravelSeconds = 1.5, maxKillsPerSecond = 3d;
            public double activeFraction = 0.75;          // share of play time spent fighting (rest: menus, travel, crafting)
            public double baseWeaponDamage = 10d, baseWeaponRate = 4d;
            public double minSurvivalHits = 6d;           // an arena is "survivable" when effective health >= this many hits
            public double equipmentDropsPerKill = 0.05;   // matches ArenaData.dropChance default; the stat bonus is applied on top
            public double weaponShareOfDrops = 0.45;      // weapons vs armour/accessories among equipment drops
            public double enhanceSpendShare = 0.45, trainingSpendShare = 0.25;   // of income, once the next arena is not the cheaper purchase
            public double passiveAtHour0 = 0.0, passiveAtHour100 = 0.25;       // passive money as a fraction of active income (default strategies)
            public double petBonusAtHour100 = 0.10;       // extra weapon damage from pets by 100 h (linear ramp), a rough pet assumption
            public int runs = 3;                          // seeded runs (equipment luck); results are averaged
        }

        public sealed class Strategy
        {
            public string name; public int buildIndex; public double passiveScale; public double riskTolerance; public bool maximiseMoney; public double enhanceShare;
        }

        public static List<Strategy> Strategies()
        {
            return new List<Strategy>
            {
                new Strategy { name = "Balanced", buildIndex = 0, passiveScale = 1.0, riskTolerance = 1.0, enhanceShare = 0.45 },
                new Strategy { name = "Combat-focused", buildIndex = 1, passiveScale = 0.6, riskTolerance = 0.8, enhanceShare = 0.60 },
                new Strategy { name = "Economy-focused", buildIndex = 6, passiveScale = 1.2, riskTolerance = 1.0, maximiseMoney = true, enhanceShare = 0.35 },
                new Strategy { name = "Automation-focused", buildIndex = 7, passiveScale = 2.2, riskTolerance = 1.0, enhanceShare = 0.40 },
                new Strategy { name = "Survival-focused", buildIndex = 4, passiveScale = 0.8, riskTolerance = 2.0, enhanceShare = 0.40 },
            };
        }

        public struct Snapshot
        {
            public double hours; public int level; public int arenaIndex; public string arena; public int weaponIlvl; public int weaponRarity; public int armourIlvl; public int armourRarity;
            public int enhance; public double dps, ehp, hitDamage, money, killsPerHour; public double moneyPerHour; public bool survivable; public int unlocked; public string limiter;
        }

        // ---------------------------------------------------------------- caches
        private sealed class StatPoint { public double dmgMult, rateMult, critFactor, hp0, hpSlope, def0, defSlope, moneyMult, xpMult, dropMult, rarityBonus; public double regen; }
        private static readonly Dictionary<long, StatPoint> cache = new Dictionary<long, StatPoint>();

        private static StatPoint Stats(int buildIndex, int level)
        {
            int q = level <= 1 ? 1 : Math.Min(120, ((level + 3) / 4) * 4);          // evaluated every 4 levels (the real engine is expensive); rounded up is slightly generous
            long key = buildIndex * 1000L + q;
            if (cache.TryGetValue(key, out StatPoint sp)) return sp;
            var a = new ProgressionSimulator.Assumptions();
            ProgressionSimulator.Build b = ProgressionSimulator.Builds()[buildIndex];
            ProgressionSimulator.Result r0 = ProgressionSimulator.Evaluate(b, q, a, 0d, 0d, 1d, 1d);
            ProgressionSimulator.Result r1 = ProgressionSimulator.Evaluate(b, q, a, 1000d, 100d, 1d, 1d);
            double sustainRate = r0.rate;
            sp = new StatPoint
            {
                dmgMult = r0.damage, rateMult = r0.rate, critFactor = StatMath.ExpectedCritFactor(r0.crit, r0.critMult),
                hp0 = r0.maxHealth, hpSlope = (r1.maxHealth - r0.maxHealth) / 1000d, def0 = r0.defense, defSlope = (r1.defense - r0.defense) / 100d,
                moneyMult = Math.Max(1d, r0.money), xpMult = Math.Max(1d, r0.characterXp), dropMult = Math.Max(1d, r0.dropChance), rarityBonus = r0.rarityBonus, regen = r0.regen,
            };
            if (sustainRate <= 0d) sp.rateMult = 1d;
            cache[key] = sp; return sp;
        }

        // ---------------------------------------------------------------- real-formula helpers
        private static double WeaponDamage(Assumptions a, int ilvl, int rarity, int enhance, WeaponGenerationConfig cfg)
        {
            RarityTier t = cfg.GetTier((Rarity)rarity);
            return a.baseWeaponDamage * cfg.DamageLevelMultiplier(ilvl) * (t.minRollMultiplier + t.maxRollMultiplier) * 0.5d * EnhancementMath.DamageMultiplier(enhance);
        }

        private static double WeaponRate(Assumptions a, int ilvl, int rarity, WeaponGenerationConfig cfg)
        {
            RarityTier t = cfg.GetTier((Rarity)rarity);
            double roll = 1d + ((t.minRollMultiplier + t.maxRollMultiplier) * 0.5d - 1d) * cfg.fireRateRollStrength;
            return a.baseWeaponRate * cfg.FireRateLevelMultiplier(ilvl) * roll;
        }

        /// <summary>Flat armour health and defence of a full armour set (helmet, chestplate, leggings, boots) at one item level and rarity (mid roll, +enhancement).</summary>
        private static void ArmourFlat(int ilvl, int rarity, int enhance, out double health, out double defense)
        {
            double lv = GearMath.Level(ilvl), rar = GearConfig.RarityMultiplier[Math.Max(0, Math.Min(6, rarity))], enh = GearMath.Enhance(enhance);
            health = (30d + 70d + 45d) * lv * rar * enh; defense = (6d + 12d + 8d + 3d) * lv * rar * enh;
        }

        /// <summary>Best rarity (0..6) that n equipment drops are expected to contain at least `slots` of (so every slot can hold one).</summary>
        private static int ExpectedBestRarity(double drops, double rarityBonus, double slots)
        {
            double[] p = ProgressionRuntime.RarityProbabilities(rarityBonus);
            double tail = 0d; int best = 0;
            for (int r = 6; r >= 0; r--) { tail += p[r]; if (drops * tail >= slots) { best = r; break; } }
            return best;
        }

        /// <summary>Expected best item level among n drops that are uniform in [min, max].</summary>
        private static double ExpectedBestLevel(double n, int min, int max) { return min + (max - min) * (n / (n + 1d)); }

        // ---------------------------------------------------------------- the simulation
        public static List<Snapshot> Run(Strategy s, Assumptions a, int seed, out List<string> notes)
        {
            notes = new List<string>();
            var rng = new Random(seed);
            WeaponGenerationConfig cfg = ScriptableObjectHelper();
            ProgressionBalance bal = BalanceRuntime.Current;
            var curve = new CharacterXpCurve(bal);
            var snaps = new List<Snapshot>();
            var arenas = WorldCatalog.Arenas;

            double hours = 0d, money = 0d, xp = 0d, killsInTier = 0d;
            int level = 1, unlocked = 1, enhance = 0, trainLevel = 0, wIlvl = 1, wRar = 0, aIlvl = 1, aRar = 0, cp = 0;
            double wDrops = 0d, aDrops = 0d, trainBonus = 0d;
            int bestIlvlSeen = 1;
            string limiter = "";
            double lastMph = 0d;

            while (hours < CheckpointHours[CheckpointHours.Length - 1] + 1e-9)
            {
                double dt = hours < 1d ? 1d / 60d : hours < 25d ? 5d / 60d : hours < 250d ? 0.5d : 2d;
                StatPoint sp = Stats(s.buildIndex, level);
                // luck: a seeded +-10 % wobble on equipment luck per step (best-of-N expectation is smooth, real drops are not)
                double luck = 0.9d + rng.NextDouble() * 0.2d;

                // equipment (expected best of N drops in the arena we farm)
                double armourFlatH, armourFlatD;
                ArmourFlat(aIlvl, aRar, Math.Min(enhance, 15), out armourFlatH, out armourFlatD);
                double weaponDmg = WeaponDamage(a, wIlvl, wRar, enhance, cfg) * (1d + trainBonus) * (1d + a.petBonusAtHour100 * Math.Min(1d, hours / 100d));
                double rate = Math.Min(WeaponRate(a, wIlvl, wRar, cfg) * sp.rateMult, bal.maxShotsPerSecond);
                double dps = weaponDmg * sp.dmgMult * rate * sp.critFactor;
                double hp = sp.hp0 + sp.hpSlope * armourFlatH, defense = sp.def0 + sp.defSlope * armourFlatD;
                double ehp = StatMath.EffectiveHealth(hp, StatMath.DamageReduction(defense, bal.defenseConstant, bal.maxDamageReduction));

                // choose the arena: best income among the unlocked, survivable arenas (maximiseMoney) or the highest survivable one
                int pick = 0; double bestScore = -1d; double bestKps = 0d; bool anySurvivable = false;
                for (int i = 0; i < unlocked && i < arenas.Count; i++)
                {
                    ArenaData ar = arenas[i];
                    double hits = ehp / Math.Max(1d, ar.enemyDamage);
                    bool ok = hits >= a.minSurvivalHits * s.riskTolerance;
                    if (!ok && i > 0) continue;
                    anySurvivable |= ok;
                    double kps = WorldSimulator.KillsPerSecond(dps, ar, ar.startPopulation);
                    double score = s.maximiseMoney ? kps * ar.moneyPerKill : i + kps * 1e-9;
                    if (score > bestScore) { bestScore = score; pick = i; bestKps = kps; }
                }
                ArenaData arena = arenas[pick];
                double kills = bestKps * 3600d * a.activeFraction * dt;
                double moneyActive = kills * arena.moneyPerKill * sp.moneyMult;
                double passive = moneyActive * s.passiveScale * (a.passiveAtHour0 + (a.passiveAtHour100 - a.passiveAtHour0) * Math.Min(2d, hours / 100d));
                double gain = moneyActive + passive;
                money += gain; xp += kills * arena.xpPerKill * sp.xpMult;
                lastMph = dt > 0d ? gain / dt : 0d;

                // level
                int newLevel = Math.Min(bal.levelCap, curve.LevelForXp((long)Math.Min(long.MaxValue / 2, xp)));
                if (newLevel > level) level = newLevel;

                // equipment drops
                double drops = kills * a.equipmentDropsPerKill * sp.dropMult * luck;
                wDrops += drops * a.weaponShareOfDrops; aDrops += drops * (1d - a.weaponShareOfDrops);
                int ilMin = arena.itemLevelMin, ilMax = arena.itemLevelMax;
                // the best drop level from this arena over everything farmed here; never worse than what we already own
                double bestW = ExpectedBestLevel(Math.Max(1d, wDrops), ilMin, ilMax), bestA = ExpectedBestLevel(Math.Max(1d, aDrops / 4d), ilMin, ilMax);
                if ((int)bestW > wIlvl) { wIlvl = (int)bestW; wDrops = Math.Min(wDrops, 200d); }
                if ((int)bestA > aIlvl) aIlvl = (int)bestA;
                int rW = ExpectedBestRarity(wDrops, sp.rarityBonus, 1d), rA = ExpectedBestRarity(aDrops, sp.rarityBonus, 4d);
                if (rW > wRar) wRar = rW; if (rA > aRar) aRar = rA;
                bestIlvlSeen = Math.Max(bestIlvlSeen, wIlvl);

                // spending: the next arena first when it is affordable and we are strong enough, then enhancement, then training
                bool bought = true; int guard = 0;
                while (bought && guard++ < 50)
                {
                    bought = false;
                    if (unlocked < arenas.Count && money >= arenas[unlocked].unlockCost && level >= arenas[unlocked].recommendedLevel - 4)
                    { money -= arenas[unlocked].unlockCost; unlocked++; bought = true; continue; }
                    if (unlocked < arenas.Count && level < arenas[unlocked].recommendedLevel - 4) limiter = "character level for " + arenas[unlocked].name;
                    else if (unlocked < arenas.Count) limiter = "money for " + arenas[unlocked].name;
                    else limiter = "everything unlocked";
                    if (enhance < IndustryConfig.EnhancementCap)
                    {
                        var c = new List<Cost>(); EnhancementMath.CostFor((Rarity)wRar, enhance + 1, c, out double em);
                        if (money * s.enhanceShare >= em && (unlocked >= arenas.Count || em < money * 0.5d)) { money -= em; enhance++; bought = true; continue; }
                    }
                    double tc = 2500d * Math.Pow(1.25d, trainLevel);
                    if (trainLevel < 200 && money * a.trainingSpendShare >= tc) { money -= tc; trainLevel++; trainBonus = trainLevel * 0.05d; bought = true; }
                }

                hours += dt;
                if (cp < CheckpointHours.Length && hours + 1e-9 >= CheckpointHours[cp])
                {
                    snaps.Add(new Snapshot { hours = CheckpointHours[cp], level = level, arenaIndex = pick, arena = arena.name, weaponIlvl = wIlvl, weaponRarity = wRar, armourIlvl = aIlvl, armourRarity = aRar,
                        enhance = enhance, dps = dps, ehp = ehp, hitDamage = arena.enemyDamage, money = money, killsPerHour = bestKps * 3600d * a.activeFraction, moneyPerHour = lastMph, survivable = anySurvivable, unlocked = unlocked, limiter = limiter });
                    cp++;
                }
            }
            return snaps;
        }

        private static WeaponGenerationConfig defaultConfig;
        private static WeaponGenerationConfig ScriptableObjectHelper()
        {
            if (defaultConfig == null) { defaultConfig = UnityEngine.ScriptableObject.CreateInstance<WeaponGenerationConfig>(); defaultConfig.hideFlags = UnityEngine.HideFlags.HideAndDontSave; }   // default tiers and growth (the project asset may override; see the report note)
            return defaultConfig;
        }

        // ---------------------------------------------------------------- report
        private static string N(double v) { return InfinityForge.Utilities.NumberFormatter.Format(v); }

        public static string BuildReport(Assumptions a = null)
        {
            a = a ?? new Assumptions();
            var sb = new StringBuilder();
            sb.AppendLine("PHASE 11 PROGRESSION MODEL (mathematical estimate from the real definitions; NOT playtesting; no save was read or written)");
            sb.AppendLine($"ASSUMPTIONS: accuracy {a.accuracy:P0}, {a.activeFraction:P0} of time fighting, search {a.baseTravelSeconds}s per kill, base weapon {a.baseWeaponDamage} dmg x {a.baseWeaponRate}/s, equipment drop chance {a.equipmentDropsPerKill:P0} per kill (x drop bonuses),");
            sb.AppendLine($"  {a.weaponShareOfDrops:P0} of drops are weapons, equipment acquired as the expected best of N drops, passive production {a.passiveAtHour0:P0} -> {a.passiveAtHour100:P0} of active income at 100 h (x strategy factor), pets +{a.petBonusAtHour100:P0} damage by 100 h,");
            sb.AppendLine($"  an arena counts as survivable when effective health covers {a.minSurvivalHits:0} hits x strategy risk factor. Arena prerequisites other than level and unlock cost (kills, bosses, mastery) are ignored, so unlock times are OPTIMISTIC.");
            sb.AppendLine("  Weapon item level, rarity and armour are modelled from drops of the arena being farmed; the weapon is never replaced by a better crafted one (crafting is not modelled).");
            sb.AppendLine("  Weapon generation uses the DEFAULT WeaponGenerationConfig tables (the project asset may differ).");
            var all = new Dictionary<string, List<List<Snapshot>>>();
            foreach (Strategy s in Strategies())
            {
                var runs = new List<List<Snapshot>>();
                for (int r = 0; r < a.runs; r++) { runs.Add(Run(s, a, 1000 + r * 77 + s.buildIndex, out _)); }
                all[s.name] = runs;
            }
            foreach (Strategy s in Strategies())
            {
                sb.AppendLine();
                sb.AppendLine($"=== {s.name} (build '{ProgressionSimulator.Builds()[s.buildIndex].name}', {a.runs} seeded runs, median shown) ===");
                sb.AppendLine("  hours | lvl | farming arena            | arenas | weapon ilvl/rar | armour ilvl/rar | enh | DPS        | eff. health | hit dmg    | money/h     | limiter");
                for (int c = 0; c < CheckpointHours.Length; c++)
                {
                    var rows = new List<Snapshot>(); foreach (var run in all[s.name]) if (c < run.Count) rows.Add(run[c]);
                    rows.Sort((x, y) => x.dps.CompareTo(y.dps)); Snapshot m = rows[rows.Count / 2];
                    sb.AppendLine($"  {m.hours,5:0.##} | {m.level,3} | {m.arena,-24} | {m.unlocked,6} | {m.weaponIlvl,5}/{m.weaponRarity,-9} | {m.armourIlvl,5}/{m.armourRarity,-9} | {m.enhance,3} | {N(m.dps),10} | {N(m.ehp),11} | {N(m.hitDamage),10} | {N(m.moneyPerHour),11} | {m.limiter}{(m.survivable ? "" : "  [NO SURVIVABLE ARENA]")}");
                }
            }
            sb.AppendLine();
            sb.AppendLine("FINDINGS (automatic checks on the table above):");
            foreach (string f in Findings(all)) sb.AppendLine("  - " + f);
            return sb.ToString();
        }

        private static List<string> Findings(Dictionary<string, List<List<Snapshot>>> all)
        {
            var list = new List<string>();
            foreach (var kv in all)
            {
                var run = kv.Value[0];
                int firstCap = -1; int lastArenaHour = -1; int unsurvivable = 0;
                for (int c = 0; c < run.Count; c++)
                {
                    if (run[c].level >= 120 && firstCap < 0) firstCap = c;
                    if (run[c].unlocked >= WorldCatalog.Arenas.Count && lastArenaHour < 0) lastArenaHour = c;
                    if (!run[c].survivable) unsurvivable++;
                }
                if (firstCap >= 0) list.Add($"{kv.Key}: level cap 120 is reached by hour {CheckpointHours[firstCap]}; all later growth comes from gear, enhancement and training.");
                if (lastArenaHour >= 0) list.Add($"{kv.Key}: all 71 arenas are unlocked by hour {CheckpointHours[lastArenaHour]} (design target: Celestial 500+ h; prerequisites other than money and level are not modelled).");
                else list.Add($"{kv.Key}: not all arenas are unlocked even at 1,000 h (last unlocked: {run[run.Count - 1].unlocked} of {WorldCatalog.Arenas.Count}); limiter: {run[run.Count - 1].limiter}.");
                if (unsurvivable > 0) list.Add($"{kv.Key}: at {unsurvivable} checkpoints no unlocked arena met the survivability rule (survivability problem).");
                var last = run[run.Count - 1];
                if (double.IsNaN(last.dps) || double.IsInfinity(last.dps) || double.IsInfinity(last.ehp)) list.Add($"{kv.Key}: a value overflowed (runaway multiplier).");
                if (last.enhance < 5) list.Add($"{kv.Key}: weapon enhancement is still below +5 at 1,000 h (enhancement costs too high or too little income).");
                for (int c = 1; c < run.Count; c++)
                    if (run[c].dps > 0d && run[c - 1].dps > 0d && run[c].dps / run[c - 1].dps < 1.05d && run[c].hours >= 25) { list.Add($"{kv.Key}: DPS grows under 5 % between hour {run[c - 1].hours} and {run[c].hours} (stagnation / excessive waiting)."); break; }
            }
            return list;
        }
    }
}
#endif
