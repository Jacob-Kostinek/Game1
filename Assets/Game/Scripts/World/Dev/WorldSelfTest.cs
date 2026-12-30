#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using System.Text;
using InfinityForge.Economy;
using InfinityForge.EnvironmentKit;
using InfinityForge.Progression;
using UnityEngine;

namespace InfinityForge.World
{
    /// <summary>
    /// DEVELOPER TOOL (Phase 8): checks the pure rules (catalog anchors, unlock and purchase rules, population, upgrades, mastery, probabilities, save round trip and repair,
    /// boss uniqueness, navigation, spatial queries, themed layouts, projectile pool). It touches the live world state only through a snapshot that is restored afterwards.
    /// Tests that need a running arena (travel, spawning, boss fights, loot stash) are WRITTEN in PHASE8_TESTS.md but not automated here.
    /// Written without being able to run it: the first Editor run is the real test.
    /// </summary>
    public static class WorldSelfTest
    {
        public static bool Run(out string report)
        {
            var text = new StringBuilder();
            int passed = 0, failed = 0;
            void Check(string name, double actual, double expected, double tol = 1e-9)
            {
                if (Math.Abs(actual - expected) <= tol * Math.Max(1d, Math.Abs(expected))) { passed++; return; }
                failed++; text.AppendLine($"  FAIL {name}: got {actual}, expected {expected}");
            }
            void True(string name, bool ok) { if (ok) { passed++; return; } failed++; text.AppendLine("  FAIL " + name); }

            SavedWorld snapshot = WorldRuntime.Snapshot();
            Wallet wallet = ProgressionRuntime.Money;
            double balance = wallet != null ? wallet.Balance : 0d;
            try
            {
                // ---- catalog ----
                True("8 dimensions", WorldCatalog.Dimensions.Count == 8);
                int inGrass = 0; foreach (ArenaData ga in WorldCatalog.ArenasOf(WorldCatalog.GrasslandsId)) inGrass++;
                True("8 grasslands arenas preserved", inGrass == 8);
                True("Phase 11: 71 arenas in total", WorldCatalog.Arenas.Count == 8 + WorldExpansion.NewArenaCount && WorldExpansion.NewArenaCount == 63);
                var ids = new HashSet<string>(); bool unique = true;
                foreach (ArenaData a in WorldCatalog.Arenas) unique &= ids.Add(a.id);
                True("arena ids unique", unique);
                ArenaData g = WorldCatalog.First;
                True("Greenfields balance preserved", g.id == "greenfields" && g.enemyHealth == 30d && g.enemyDamage == 5d && g.moneyPerKill == 10d && g.xpPerKill == 5d && Math.Abs(g.dropChance - 0.05d) < 1e-9);
                double[] hp = { 30, 300, 1000, 3500, 12000, 45000, 150000, 500000 };
                for (int i = 0; i < 8; i++) Check("arena " + (i + 1) + " health", WorldCatalog.Arena(i).enemyHealth, hp[i]);
                bool grows = true;
                for (int i = 1; i < 8; i++) grows &= WorldCatalog.Arena(i).enemyHealth > WorldCatalog.Arena(i - 1).enemyHealth && WorldCatalog.Arena(i).moneyPerKill > WorldCatalog.Arena(i - 1).moneyPerKill && WorldCatalog.Arena(i).unlockCost > WorldCatalog.Arena(i - 1).unlockCost;
                True("arena stats and costs increase", grows);
                True("Wasteland is playable and gated by the Heart of the Wild", WorldCatalog.TryDimension("wasteland", out DimensionData w) && w.playable && w.requirements.Count == 1 && w.requirements[0].target == "heart_of_the_wild");
                int[] perDim = { 8, 6, 7, 8, 9, 10, 11, 12 }; bool counts8 = true;
                for (int i = 0; i < 8; i++) counts8 &= WorldCatalog.ArenasOf(WorldCatalog.Dimensions[i].id).Count == perDim[i];
                True("arena count per dimension 8/6/7/8/9/10/11/12", counts8);
                bool chain = true, rising = true, dimBoss = true;
                for (int i = 8; i < WorldCatalog.Arenas.Count; i++) { ArenaData a = WorldCatalog.Arena(i), pa = WorldCatalog.Arena(i - 1); rising &= a.enemyHealth > pa.enemyHealth && a.moneyPerKill > pa.moneyPerKill && a.unlockCost > pa.unlockCost; chain &= a.requirements.Count >= 2; }
                foreach (DimensionData dd in WorldCatalog.Dimensions) dimBoss &= dd.bossId != null && BossCatalog.TryGet(dd.bossId, out BossData bb) && bb.dimensionBoss;
                True("expansion arenas rise in difficulty and have requirements", rising && chain);
                True("every dimension has a dimension boss", dimBoss);
                True("Greenfields unlocked by default", WorldRuntime.IsUnlocked("greenfields"));
                int[] start = { 10, 15, 20, 25, 30, 35, 40, 50 }, max = { 100, 125, 150, 175, 200, 250, 300, 350 };
                for (int i = 0; i < 8; i++) { ArenaData a = WorldCatalog.Arena(i); True("population targets arena " + (i + 1), a.startPopulation == start[i] && a.maxPopulation == max[i]); }
                for (int i = 0; i < 8; i++) { double s = 0d; foreach (double wgt in WorldCatalog.Arena(i).speciesWeights) s += wgt; True("species weights positive arena " + (i + 1), s > 0d); }
                True("29 bosses with arenas", BossCatalog.All.Count == 8 + WorldExpansion.NewBossCount && BossCatalog.TryForArena("heart_of_grasslands", out BossData hb) && hb.dimensionBoss);
                bool phasesOk = true;
                foreach (BossData b in BossCatalog.All) { double last = 2d; foreach (BossPhase p in b.phases) { phasesOk &= p.enterAtFraction < last + 1e-9 && p.moves != null && p.moves.Length > 0; last = p.enterAtFraction; } phasesOk &= b.phases[0].enterAtFraction >= 1d; }
                True("boss phases descend and have moves", phasesOk);

                // ---- classification and species ----
                ArenaRules.ClassificationProbabilities(0, 0, out double pn, out double pe, out double pr);
                Check("classification probabilities sum to 1", pn + pe + pr, 1d);
                True("base elite 4% and rare 0.5%", Math.Abs(pe - 0.04d) < 1e-9 && Math.Abs(pr - 0.005d) < 1e-9);
                ArenaRules.ClassificationProbabilities(100, 100, out pn, out pe, out pr);
                True("elite and rare chances are capped", pe <= WorldTuning.EliteChanceCap + 1e-9 && pr <= WorldTuning.RareChanceCap + 1e-9);
                True("classification multipliers", Classes.Get(Classification.Elite).hp == 5 && Classes.Get(Classification.Rare).hp == 15 && Classes.Get(Classification.Miniboss).hp == 50 && !Classes.Get(Classification.Miniboss).sharesPopulation);
                var alive = new int[6];
                var counts = new int[6]; ArenaData heart = WorldCatalog.Arena(7);
                for (int i = 0; i < 6000; i++) counts[(int)ArenaRules.PickSpecies(heart, (i + 0.5d) / 6000d, alive, 0)]++;
                bool allSpecies = true; for (int i = 0; i < 6; i++) allSpecies &= counts[i] > 0;
                True("full roster in the last arena", allSpecies);
                var grass = new int[6]; for (int i = 0; i < 1000; i++) grass[(int)ArenaRules.PickSpecies(g, (i + 0.5d) / 1000d, alive, 0)]++;
                True("Greenfields is mostly Swarmers", grass[(int)SpeciesId.Swarmer] > 500 && grass[(int)SpeciesId.Colossus] == 0);
                var capped = new int[6]; capped[(int)SpeciesId.Spitter] = 40; capped[(int)SpeciesId.Swarmer] = 60;
                bool noSpitter = true; for (int i = 0; i < 500; i++) noSpitter &= ArenaRules.PickSpecies(heart, (i + 0.5d) / 500d, capped, 100) != SpeciesId.Spitter;
                True("spitter share cap stops more spitters", noSpitter);

                // ---- upgrades ----
                bool costsOk = true, effectsOk = true;
                foreach (ArenaData a in WorldCatalog.Arenas)
                    foreach (UpgradeDef def in ArenaRules.Upgrades)
                    {
                        int n = ArenaRules.MaxRanks(def, a); double prev = 0d;
                        for (int r = 0; r < n; r++) { double c = ArenaRules.Cost(def, a, r); costsOk &= c > prev && c > 0d; prev = c; }
                        effectsOk &= ArenaRules.EffectValue(def, a, n) >= ArenaRules.EffectValue(def, a, 0) - 1e-9 || def.id == UpgradeIds.Respawn;
                    }
                True("upgrade costs strictly increase", costsOk);
                True("upgrade effects never go backwards", effectsOk);
                ArenaRules.TryUpgrade(UpgradeIds.Population, out UpgradeDef pop);
                int[] ranks = { 18, 22, 26, 30, 34, 43, 52, 60 };
                for (int i = 0; i < 8; i++) { int expected = Math.Min(ranks[i], (Math.Min(WorldCatalog.Arena(i).maxPopulation, WorldTuning.TechnicalPopulationLimit) - WorldCatalog.Arena(i).startPopulation) / 5); Check("population ranks arena " + (i + 1), ArenaRules.MaxRanks(pop, WorldCatalog.Arena(i)), expected); }
                Check("capacity at max ranks equals the maximum (<= technical limit)", ArenaRules.Capacity(heart, ArenaRules.MaxRanks(pop, heart)), Math.Min(heart.maxPopulation, WorldTuning.TechnicalPopulationLimit));
                Check("respawn minimum delay", ArenaRules.RespawnSeconds(g, 1000), WorldTuning.MinRespawnSeconds);
                Check("last-rank cost multiple", ArenaRules.Cost(pop, g, ArenaRules.MaxRanks(pop, g) - 1) / ArenaRules.Cost(pop, g, 0), pop.lastRankMultiplier, 0.02);

                // ---- mastery ----
                bool masteryOk = true;
                for (int l = 1; l <= WorldTuning.MasteryCap; l++) masteryOk &= ArenaRules.MasteryLevel(ArenaRules.MasteryCumulative(l)) == l;
                True("mastery curve round trips for every level", masteryOk);
                Check("mastery cap", ArenaRules.MasteryLevel(1e18), WorldTuning.MasteryCap);
                ArenaRules.MasteryBonuses(WorldTuning.MasteryCap, out double bm, out double bx, out double bl);
                True("mastery bonuses at the cap are moderate", bm > 0.2d && bm < 0.5d && bx > 0.2d && bx < 0.5d && bl > 0.2d && bl < 0.5d);
                True("boss hunting bonus grows with level", ArenaRules.BossHuntingDamageBonus(1) == 0d && ArenaRules.BossHuntingDamageBonus(50) > ArenaRules.BossHuntingDamageBonus(10));
                True("boss hunting and arena mastery skills are active", SkillCatalog.TryGet("boss_hunting", out SkillDefinition bh) && bh.Active && SkillCatalog.TryGet("arena_mastery", out SkillDefinition am) && am.Active);

                // ---- state: unlock, purchase, population, boss uniqueness, save ----
                WorldRuntime.Reset();
                True("unlock refused when requirements are missing", !WorldRuntime.TryUnlock("overgrown_fields", out string why1) || ProgressionRuntime.CharacterLevelValue >= 5);
                if (wallet != null && ProgressionRuntime.CharacterLevelValue < 5)
                {
                    wallet.SetBalance(1e12);
                    True("unlock never charges when refused", !WorldRuntime.TryUnlock("overgrown_fields", out string whyX) && Math.Abs(wallet.Balance - 1e12) < 1e-3);
                }
                True("unknown arena refused", !WorldRuntime.TryUnlock("nope", out string why2));
                True("the first arena cannot be bought again", !WorldRuntime.TryUnlock("greenfields", out string why3));
                if (wallet != null)
                {
                    WorldRuntime.Progress("overgrown_fields").unlocked = true;
                    double before = 1e12; wallet.SetBalance(before);
                    True("already unlocked arena is not charged again", !WorldRuntime.TryUnlock("overgrown_fields", out string why4) && Math.Abs(wallet.Balance - before) < 1e-6);
                    ArenaData og = WorldCatalog.Arena(1);
                    ArenaRules.TryUpgrade(UpgradeIds.Reward, out UpgradeDef rew);
                    double cost0 = ArenaRules.Cost(rew, og, 0);
                    True("upgrade purchase succeeds", WorldRuntime.TryBuyUpgrade(og.id, UpgradeIds.Reward, out string why5));
                    Check("upgrade charged the displayed cost", before - wallet.Balance, cost0, 1e-6);
                    Check("rank increased", WorldRuntime.UpgradeRank(og.id, UpgradeIds.Reward), 1);
                    wallet.SetBalance(0d);
                    True("upgrade refused without money", !WorldRuntime.TryBuyUpgrade(og.id, UpgradeIds.Reward, out string why6) && WorldRuntime.UpgradeRank(og.id, UpgradeIds.Reward) == 1);
                    wallet.SetBalance(1e15);
                    int n = ArenaRules.MaxRanks(rew, og);
                    for (int i = 0; i < n + 5; i++) WorldRuntime.TryBuyUpgrade(og.id, UpgradeIds.Reward, out string _);
                    Check("upgrade stops at max rank", WorldRuntime.UpgradeRank(og.id, UpgradeIds.Reward), n);
                    True("locked arena upgrade refused", !WorldRuntime.TryBuyUpgrade("forgotten_ruins", UpgradeIds.Loot, out string why7));
                }

                ArenaData ov = WorldCatalog.Arena(1);
                Check("selected population defaults to the start value", WorldRuntime.SelectedPopulation(ov), ov.startPopulation);
                WorldRuntime.SetSelectedPopulation(ov, 10000);
                Check("selected population cannot exceed capacity", WorldRuntime.SelectedPopulation(ov), WorldRuntime.Capacity(ov));
                WorldRuntime.SetSelectedPopulation(ov, -5);
                Check("selected population minimum is 1", WorldRuntime.SelectedPopulation(ov), 1);
                WorldRuntime.SetSelectedPopulation(ov, 12);

                BossData king = BossCatalog.All[0];
                True("first clear reported once", WorldRuntime.RegisterBossDefeat(king, 50d) && !WorldRuntime.RegisterBossDefeat(king, 40d) && !WorldRuntime.RegisterBossDefeat(king, 70d));
                Check("completions counted", WorldRuntime.BossState(king.id).completions, 3);
                Check("best time keeps the fastest", WorldRuntime.BossState(king.id).bestSeconds, 40d);
                WorldRuntime.AddMasteryXp(g, 1000d);
                True("mastery xp raises the level", WorldRuntime.MasteryLevel(g.id) > 1);

                SavedWorld export = WorldRuntime.Export();
                export.arenas.Add(new SavedArena { id = "future_arena_x", unlocked = true });
                export.bosses.Add(new SavedBoss { id = "future_boss_y", completions = 2 });
                var bad = new SavedArena { id = "forgotten_ruins", unlocked = true, masteryXp = double.NaN, selectedPopulation = -9 };
                bad.upgrades["loot"] = -5; bad.upgrades["not_an_upgrade"] = 3; bad.stats.kills = new long[2];
                export.arenas.Add(bad);
                export.currentArena = "wasteland_1";
                True("import accepts the data", WorldRuntime.Import(export));
                Check("current arena falls back to Greenfields", WorldRuntime.CurrentArenaId == "greenfields" ? 1 : 0, 1);
                Check("round trip rank", WorldRuntime.UpgradeRank("overgrown_fields", UpgradeIds.Reward), wallet != null ? ArenaRules.MaxRanks(rewDef(), WorldCatalog.Arena(1)) : 0);
                Check("round trip selected population", WorldRuntime.Progress("overgrown_fields").selectedPopulation, 12);
                Check("round trip boss completions", WorldRuntime.BossState(king.id).completions, 3);
                True("negative rank repaired", WorldRuntime.UpgradeRank("forgotten_ruins", UpgradeIds.Loot) == 0);
                True("NaN mastery repaired", WorldRuntime.Progress("forgotten_ruins").masteryXp == 0d);
                True("short stat arrays repaired", WorldRuntime.Progress("forgotten_ruins").stats.kills.Length == 6);
                SavedWorld again = WorldRuntime.Export();
                True("unknown ids survive a second save", again.arenas.Exists(a => a.id == "future_arena_x") && again.bosses.Exists(b => b.id == "future_boss_y"));
                True("null world imports as a fresh start", !WorldRuntime.Import(null) && WorldRuntime.IsUnlocked("greenfields") && !WorldRuntime.IsUnlocked("overgrown_fields"));

                // ---- requirements ----
                True("level requirement text", WorldRuntime.Evaluate(new Requirement(ReqKind.CharacterLevel, null, 1)).met);
                True("reserved requirement kinds never pass", !WorldRuntime.Evaluate(new Requirement(ReqKind.Research, "x", 1)).met && !WorldRuntime.Evaluate(new Requirement(ReqKind.Research, "x", 1)).available);
                True("boss requirement", !WorldRuntime.Evaluate(new Requirement(ReqKind.BossDefeated, "swarmer_king", 1)).met);

                // ---- navigation ----
                var nav = new NavGrid(0f, 0f, 20f, 20f, 2f);
                nav.Build((x, z) => Mathf.Abs(x) < 1.5f && z > -12f && z < 12f);   // a wall down the middle with gaps at both ends
                True("wall cells blocked", nav.BlockedCount > 0 && nav.IsBlocked(0.2f, 0f));
                nav.Recompute(10f, 0f);
                True("target reachable around the wall", nav.Reachable(-10f, 0f));
                Vector2 dir = nav.Direction(-10f, 0f);
                True("path leads away from the wall first", dir.sqrMagnitude > 0.5f && !nav.LineClear(-10f, 0f, 10f, 0f));
                True("line of sight on open ground", nav.LineClear(-10f, -15f, 10f, -15f));
                var nav2 = new NavGrid(0f, 0f, 20f, 20f, 2f);
                nav2.Build((x, z) => Mathf.Abs(x) < 1.5f);   // a complete wall: the left half cannot reach the right half
                nav2.Recompute(10f, 0f);
                True("unreachable side detected", !nav2.Reachable(-10f, 0f) && nav2.Reachable(10f, 5f) && !nav2.IsSpawnable(-10f, 0f));
                True("blocked target moves to a walkable cell", nav.NearestWalkable(0f, 0f) >= 0);
                var grid = new SpatialGrid(0f, 0f, 20f, 20f, 3f);
                grid.Add(0, 0f, 0f); grid.Add(1, 0.5f, 0f); grid.Add(2, 15f, 15f);
                int used = grid.Separation(0, 0f, 0f, 2f, out float px, out float pz);
                True("separation pushes away from a close neighbour only", used == 1 && px < 0f && Math.Abs(pz) < 1e-3f);
                Check("spatial count within radius", grid.CountWithin(0f, 0f, 2f), 2);

                // ---- themed layouts (pure) ----
                for (int i = 1; i < 8; i++)
                {
                    ArenaData a = WorldCatalog.Arena(i);
                    List<Placement> layout = ThemedLayout.Generate(a, out int sites, out List<string> problems);
                    True("themed layout valid: " + a.name + (problems != null && problems.Count > 0 ? " (" + problems[0] + ")" : ""), layout != null && (problems == null || problems.Count == 0));
                    True("themed layout has sites: " + a.name, sites > 0);
                    ArenaSpec spec = ThemedLayout.SpecFor(a);
                    True("open fraction >= 80%: " + a.name, layout != null && GrasslandsLayout.OpenFraction(layout, spec) >= GrasslandsLayout.MinOpenFraction - 1e-4f);
                }

                // ---- projectile pool ----
                var holder = new GameObject("WorldSelfTestFx");
                try
                {
                    var fx = new CombatFx(holder.transform, null, null);
                    for (int i = 0; i < CombatFx.MaxProjectiles + 20; i++) fx.FireProjectile(Vector3.zero, Vector3.forward, 5f, 1d, 5f);
                    True("projectile pool is capped (no growth)", fx.ActiveProjectiles == CombatFx.MaxProjectiles && fx.DroppedProjectiles == 20);
                    fx.Clear();
                    True("clear releases every projectile", fx.ActiveProjectiles == 0 && fx.ActiveTelegraphs == 0);
                }
                finally { UnityEngine.Object.DestroyImmediate(holder); }

                // ---- stats window ----
                var win = new StatsWindow();
                for (int i = 0; i < 700; i++) win.Tick(0.1f, i * 0.1f);
                for (int i = 0; i < 50; i++) win.AddKill(10d, 5d, 0, 1d);
                True("insufficient data flag then rates", win.HasEnoughData && win.KillsPerMinute > 0d);
                var empty = new StatsWindow(); empty.Tick(1f, 1f);
                True("no rates without enough data", !empty.HasEnoughData);
            }
            catch (Exception e)
            {
                failed++; text.AppendLine("  EXCEPTION: " + e);
            }
            finally
            {
                WorldRuntime.Restore(snapshot);
                if (wallet != null) wallet.SetBalance(balance);
            }

            report = failed == 0 ? $"Phase 8 world: all {passed} checks passed." : $"Phase 8 world: {failed} FAILED, {passed} passed.\n{text}";
            return failed == 0;
        }

        private static UpgradeDef rewDef() { ArenaRules.TryUpgrade(UpgradeIds.Reward, out UpgradeDef d); return d; }
    }
}
#endif
