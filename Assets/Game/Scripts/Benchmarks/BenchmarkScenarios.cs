#if UNITY_EDITOR || DEBUG
using System.Collections.Generic;
using InfinityForge.Presentation;

namespace InfinityForge.Benchmarks
{
    public enum ScenarioKind { Combat, Soak, Cleanup, Regression }

    /// <summary>Which visual-settings set a run uses. Every run starts from the DEFAULT preferences (not your saved ones) so runs are comparable.</summary>
    /// <summary>V6-V8 revision: what the minimap does during a scenario. Default leaves the player's own map settings alone.</summary>
    public enum MapBenchMode { Default, Off, Compact, Expanded }

    public enum PrefsVariant { Defaults, ParticlesHalf, ParticlesOff, NumbersAll, NumbersCombined, NumbersDisabled, PresentationMinimal, EnvironmentOff }

    /// <summary>One repeatable benchmark scenario. Same seed + same settings = same enemy placement, aim sweep and shot schedule.</summary>
    public sealed class BenchmarkScenario
    {
        public string name;
        public string description;
        public ScenarioKind kind = ScenarioKind.Combat;
        public int enemies;                 // enemies kept alive (replaced as soon as they die)
        public float shotsPerSecond;        // synthetic shots of the equipped weapon (ignores its fire rate); 0 = none
        public bool equippedTrigger;        // hold the real trigger instead (the equipped weapon's own fire rate)
        public float warmupSeconds = 3f;
        public float durationSeconds = 30f;
        public float ringMin = 12f, ringMax = 26f;     // enemy spawn distance from the player (metres)
        public float aimDegreesPerSecond = 60f;        // the aim point sweeps around the player
        public PrefsVariant prefs = PrefsVariant.Defaults;
        public bool logsEnabled;            // false = Console info/warnings suppressed during the run (errors still shown)
        public int seed = 1234;
        public float lootDropsPerSecond;     // V6-V8: extra guaranteed loot drops around the player (the loot visuals and pickups cost)
        public MapBenchMode map = MapBenchMode.Default;   // V6-V8 revision: Off / Compact / Expanded forces the minimap state for the run (in memory, never saved)
        public string dimensionId;            // Phase 11: applies this dimension's atmosphere (fog, ambient, background) and ambient particles for the run; null = Grasslands as before
        public float spawnEffectsPerSecond;  // V6-V8 revision: enemy spawn emergence bursts per second (dust and grass blades), to measure the effect budget
        public bool spreadAcrossArena;       // V6-V8 revision: enemies start spread over the whole arena instead of in a ring around the player
        public int rangeLanes;               // V6-V8: > 0 also draws a full test Range View facility with this many lanes, robots and targets

        public BenchmarkScenario Clone(string newName, string newDescription)
        {
            BenchmarkScenario c = (BenchmarkScenario)MemberwiseClone();
            c.name = newName;
            c.description = newDescription;
            return c;
        }
    }

    public sealed class BenchmarkSuite
    {
        public string name, description;
        public List<BenchmarkScenario> scenarios = new List<BenchmarkScenario>();
        public float EstimatedSeconds { get { float t = 0f; foreach (var s in scenarios) t += s.warmupSeconds + s.durationSeconds + 3f; return t; } }
    }

    public static class BenchmarkScenarios
    {
        public static BenchmarkScenario Idle() { return new BenchmarkScenario { name = "Idle", description = "Empty arena: no enemies, no shooting. The floor every other scenario is compared with." }; }

        public static BenchmarkScenario CombatLight() { return new BenchmarkScenario { name = "CombatLight", enemies = 10, equippedTrigger = true, description = "10 enemies, the player holds the trigger with the equipped weapon at its real fire rate (what normal play looks like)." }; }

        public static BenchmarkScenario CombatDense() { return new BenchmarkScenario { name = "CombatDense", enemies = 60, shotsPerSecond = 15f, description = "60 enemies, 15 shots/s (an SMG-class rate)." }; }

        public static BenchmarkScenario CombatExtreme() { return new BenchmarkScenario { name = "CombatExtreme", enemies = 150, shotsPerSecond = 40f, description = "150 enemies, 40 shots/s: far beyond the planned normal density, to find the limit." }; }

        public static BenchmarkScenario FireStress() { return new BenchmarkScenario { name = "FireStress", enemies = 20, shotsPerSecond = 60f, description = "High-fire-rate weapon stress: 60 shots/s into 20 enemies (many live bullets, many trails and muzzle flashes)." }; }

        public static BenchmarkScenario CollisionStress() { return new BenchmarkScenario { name = "CollisionStress", enemies = 120, shotsPerSecond = 40f, ringMin = 4f, ringMax = 9f, description = "Projectile collision stress: 120 enemies packed 4-9 m around the player, 40 shots/s (every bullet sweeps through many colliders)." }; }

        public static BenchmarkScenario LootHeavy() { return new BenchmarkScenario { name = "LootHeavy", enemies = 40, shotsPerSecond = 20f, lootDropsPerSecond = 12f, description = "Large loot quantities: 12 guaranteed drops per second (rarities mixed) while fighting 40 enemies; checks loot visuals, pickups and the effect budget." }; }

        public static BenchmarkScenario RangeFull() { return new BenchmarkScenario { name = "RangeFull", enemies = 0, rangeLanes = 24, description = "Shooting Range View with a full 24-lane facility (24 robots, weapon models, targets, animation, ambient particles) drawn while the arena idles." }; }

        public static BenchmarkScenario RangeAndCombat() { return new BenchmarkScenario { name = "RangeAndCombat", enemies = 40, shotsPerSecond = 15f, rangeLanes = 24, description = "Worst case: a full 24-lane Range View drawn at the same time as 40-enemy combat." }; }

        private static BenchmarkScenario Numbers(PrefsVariant v)
        {
            return new BenchmarkScenario { name = "Numbers_" + v, enemies = 100, shotsPerSecond = 30f, prefs = v, description = "Damage-number cost: 100 enemies, 30 shots/s, damage number mode " + v + "." };
        }

        public static List<BenchmarkSuite> BuildSuites()
        {
            var list = new List<BenchmarkSuite>();

            var standard = new BenchmarkSuite { name = "Standard", description = "Idle, light, dense, extreme combat, high fire rate, collision stress." };
            standard.scenarios.AddRange(new[] { Idle(), CombatLight(), CombatDense(), CombatExtreme(), FireStress(), CollisionStress() });
            list.Add(standard);

            var numbers = new BenchmarkSuite { name = "DamageNumbers", description = "Same dense fight with damage numbers All / Combined / Disabled." };
            numbers.scenarios.AddRange(new[] { Numbers(PrefsVariant.NumbersAll), Numbers(PrefsVariant.NumbersCombined), Numbers(PrefsVariant.NumbersDisabled) });
            list.Add(numbers);

            var visual = new BenchmarkSuite { name = "VisualSettings", description = "CombatExtreme with different visual settings, plus Console logging on, to see what each costs." };
            BenchmarkScenario ext = CombatExtreme();
            visual.scenarios.Add(ext.Clone("Visual_Defaults", "CombatExtreme with default visual settings (the reference for this group)."));
            BenchmarkScenario half = ext.Clone("Visual_ParticlesHalf", "CombatExtreme, particle density 50%."); half.prefs = PrefsVariant.ParticlesHalf; visual.scenarios.Add(half);
            BenchmarkScenario off = ext.Clone("Visual_ParticlesOff", "CombatExtreme, particle density 0%."); off.prefs = PrefsVariant.ParticlesOff; visual.scenarios.Add(off);
            BenchmarkScenario nd = ext.Clone("Visual_NumbersDisabled", "CombatExtreme, damage numbers disabled."); nd.prefs = PrefsVariant.NumbersDisabled; visual.scenarios.Add(nd);
            BenchmarkScenario min = ext.Clone("Visual_PresentationMinimal", "CombatExtreme with every presentation effect off (isolates the whole presentation layer's cost)."); min.prefs = PrefsVariant.PresentationMinimal; visual.scenarios.Add(min);
            BenchmarkScenario logs = ext.Clone("Visual_ConsoleLogsOn", "CombatExtreme with Console logging enabled (Damageable logs every hit in Editor/dev builds)."); logs.logsEnabled = true; visual.scenarios.Add(logs);
            list.Add(visual);

            var env = new BenchmarkSuite { name = "Environments", description = "V6-V8: Grasslands combat (light, dense, high fire rate), large loot quantities, environment effects on / off, and the full Range View." };
            env.scenarios.AddRange(new[]
            {
                CombatLight().Clone("Grass_CombatLight", "Grasslands combat, normal density (10 enemies, real weapon fire rate)."),
                CombatDense().Clone("Grass_CombatDense", "Grasslands combat, dense (60 enemies, 15 shots/s)."),
                FireStress().Clone("Grass_FireStress", "Grasslands, high fire rate (60 shots/s into 20 enemies)."),
                LootHeavy()
            });
            BenchmarkScenario envOn = CombatDense().Clone("Env_EffectsOn", "CombatDense with environment effects at 100% (wind sway and ambient particles).");
            BenchmarkScenario envOff = CombatDense().Clone("Env_EffectsOff", "CombatDense with environment effects at 0% (isolates the cost of wind and ambient particles)."); envOff.prefs = PrefsVariant.EnvironmentOff;
            env.scenarios.Add(envOn); env.scenarios.Add(envOff);
            env.scenarios.Add(RangeFull()); env.scenarios.Add(RangeAndCombat());
            // larger arena, minimap and spawn presentation (V6-V8 revision)
            BenchmarkScenario spread = CombatDense().Clone("Arena_Spread", "Large arena: 60 enemies start spread over the whole 100 x 100 m arena and converge on the player (many animated models, far and near).");
            spread.spreadAcrossArena = true;
            env.scenarios.Add(spread);
            BenchmarkScenario mapOff = CombatDense().Clone("Map_Off", "CombatDense with the minimap disabled (reference for the minimap cost)."); mapOff.map = MapBenchMode.Off;
            BenchmarkScenario mapOn = CombatDense().Clone("Map_Compact", "CombatDense with the compact minimap at its default size and 10 Hz."); mapOn.map = MapBenchMode.Compact;
            BenchmarkScenario mapBig = CombatDense().Clone("Map_Expanded", "CombatDense with the expanded arena map open (larger redraw, 5 Hz)."); mapBig.map = MapBenchMode.Expanded;
            BenchmarkScenario mapCrowd = CombatExtreme().Clone("Map_CrowdCompact", "150 enemies and 40 shots/s with the compact minimap on: checks that marker clustering keeps a crowd cheap."); mapCrowd.map = MapBenchMode.Compact;
            BenchmarkScenario mapLoot = LootHeavy().Clone("Map_LootCompact", "LootHeavy (12 drops/s) with the compact minimap on: loot markers and rarity colours under load."); mapLoot.map = MapBenchMode.Compact;
            env.scenarios.Add(mapOff); env.scenarios.Add(mapOn); env.scenarios.Add(mapBig); env.scenarios.Add(mapCrowd); env.scenarios.Add(mapLoot);
            BenchmarkScenario spawnFx = CombatLight().Clone("SpawnEffects", "Enemy spawn presentation stress: 12 emergence bursts per second (dust and grass blades) during light combat.");
            spawnFx.spawnEffectsPerSecond = 12f;
            env.scenarios.Add(spawnFx);
            list.Add(env);

            // Phase 11: what each dimension's atmosphere (fog, ambient light, background) and ambient particle style cost. The scenario still uses the benchmark's own Grasslands enemies,
            // so this isolates presentation cost; enemy-model cost per dimension and boss encounters are NOT covered here (see Docs/PHASE11_PERFORMANCE.md).
            var dims = new BenchmarkSuite { name = "Dimensions", description = "CombatDense under each dimension's atmosphere and ambient particles (presentation cost only)." };
            foreach (string dimId in new[] { "wasteland", "forgotten_sands", "frozen_realm", "inferno", "cyberworld", "void", "celestial_realm" })
            {
                BenchmarkScenario ds = CombatDense().Clone("Dim_" + dimId, "CombatDense with the " + dimId + " atmosphere and ambient particles.");
                ds.dimensionId = dimId; dims.scenarios.Add(ds);
            }
            list.Add(dims);

            var soak10 = new BenchmarkSuite { name = "Soak10min", description = "10 minutes of steady dense combat; reports 30 s windows to expose memory growth and slowdown." };
            soak10.scenarios.Add(new BenchmarkScenario { name = "Soak10min", kind = ScenarioKind.Soak, enemies = 60, shotsPerSecond = 12f, durationSeconds = 600f, warmupSeconds = 5f, description = "Extended session: 60 enemies, 12 shots/s for 10 minutes." });
            list.Add(soak10);

            var soak60 = new BenchmarkSuite { name = "Soak60min", description = "60 minutes of the same fight (leave it running)." };
            soak60.scenarios.Add(new BenchmarkScenario { name = "Soak60min", kind = ScenarioKind.Soak, enemies = 60, shotsPerSecond = 12f, durationSeconds = 3600f, warmupSeconds = 5f, description = "Extended session: 60 enemies, 12 shots/s for 60 minutes." });
            list.Add(soak60);

            var cleanup = new BenchmarkSuite { name = "CleanupAndReload", description = "Load the arena, remove everything, check the presentation pools return to empty, then reload the scene 3 times and check nothing accumulates." };
            cleanup.scenarios.Add(new BenchmarkScenario { name = "CleanupAndReload", kind = ScenarioKind.Cleanup, enemies = 60, shotsPerSecond = 20f, durationSeconds = 20f, description = "Presentation cleanup and scene reload check." });
            list.Add(cleanup);

            var regression = new BenchmarkSuite { name = "Regression", description = "Runs every existing self-test (combat, economy, saving, automation, presentation, benchmark maths)." };
            regression.scenarios.Add(new BenchmarkScenario { name = "Regression", kind = ScenarioKind.Regression, warmupSeconds = 0f, durationSeconds = 0f, description = "All self-tests." });
            list.Add(regression);

            var full = new BenchmarkSuite { name = "Full", description = "Standard + DamageNumbers + VisualSettings + Environments + CleanupAndReload + Regression." };
            foreach (string n in new[] { "Standard", "DamageNumbers", "VisualSettings", "Environments", "CleanupAndReload", "Regression" })
                foreach (BenchmarkSuite s in list) if (s.name == n) full.scenarios.AddRange(s.scenarios);
            list.Add(full);
            return list;
        }

        /// <summary>The preference set a variant stands for (always starts from the defaults).</summary>
        public static VisualPreferences PrefsFor(PrefsVariant v)
        {
            VisualPreferences p = new VisualPreferences();
            switch (v)
            {
                case PrefsVariant.ParticlesHalf: p.particleDensity = 0.5f; break;
                case PrefsVariant.ParticlesOff: p.particleDensity = 0f; break;
                case PrefsVariant.EnvironmentOff: p.environmentEffects = 0f; break;
                case PrefsVariant.NumbersAll: p.damageNumberMode = DamageNumberMode.All; break;
                case PrefsVariant.NumbersCombined: p.damageNumberMode = DamageNumberMode.Combined; break;
                case PrefsVariant.NumbersDisabled: p.damageNumberMode = DamageNumberMode.Disabled; break;
                case PrefsVariant.PresentationMinimal:
                    p.particleDensity = 0f; p.muzzleFlashIntensity = 0f; p.projectileTrailVisibility = 0f; p.impactIntensity = 0f;
                    p.deathEffectIntensity = 0f; p.lootEffectIntensity = 0f; p.environmentEffects = 0f; p.damageNumberMode = DamageNumberMode.Disabled; p.screenShake = 0f;
                    break;
            }
            p.Clamp();
            return p;
        }

        public static string Describe(VisualPreferences p)
        {
            return "particles " + (p.particleDensity * 100f).ToString("0") + "%, flash " + p.muzzleFlashIntensity.ToString("0.0#") + ", trails " + p.projectileTrailVisibility.ToString("0.0#")
                + ", impact " + p.impactIntensity.ToString("0.0#") + ", death " + p.deathEffectIntensity.ToString("0.0#") + ", loot " + p.lootEffectIntensity.ToString("0.0#")
                + ", environment " + p.environmentEffects.ToString("0.0#") + ", numbers " + p.damageNumberMode + ", shake " + p.screenShake.ToString("0.0#");
        }
    }
}
#endif
