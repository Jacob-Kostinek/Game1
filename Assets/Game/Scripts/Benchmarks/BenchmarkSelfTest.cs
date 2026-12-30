#if UNITY_EDITOR || DEBUG
using System.Collections.Generic;
using System.Text;
using InfinityForge.Presentation;
using UnityEngine;

namespace InfinityForge.Benchmarks
{
    /// <summary>Checks the benchmark maths, report/comparison formatting and scenario definitions (V2.7). No scene needed.</summary>
    public static class BenchmarkSelfTest
    {
        public static bool Run(out string report)
        {
            var sb = new StringBuilder();
            int failed = 0, total = 0;
            void Check(string name, bool ok) { total++; if (!ok) { failed++; sb.Append("FAIL ").Append(name).Append('\n'); } }

            float[] v = new float[100];
            for (int i = 0; i < 100; i++) v[i] = i + 1;
            FrameStats s = FrameStats.Compute(v, 100);
            Check("stats avg", Mathf.Approximately(s.avg, 50.5f));
            Check("stats median", Mathf.Approximately(s.median, 50f));
            Check("stats p95", Mathf.Approximately(s.p95, 95f));
            Check("stats p99", Mathf.Approximately(s.p99, 99f));
            Check("stats max/min", Mathf.Approximately(s.max, 100f) && Mathf.Approximately(s.min, 1f));
            Check("stats over 16.7 ms", Mathf.Approximately(s.pctOver16_7, 84f));
            Check("stats over 50 ms", s.over50ms == 50);
            Check("stats fps", Mathf.Abs(s.LowFps1 - 1000f / 99f) < 0.01f);
            FrameStats empty = FrameStats.Compute(null, 0);
            Check("stats empty", empty.count == 0 && empty.avg == 0f);
            float[] partial = { 5f, 1f, 9f, 100f };
            Check("stats uses only n values", Mathf.Approximately(FrameStats.Compute(partial, 3).max, 9f));

            var a = new BenchmarkResult { id = "a", scenario = "S", runtimeKind = "Editor", gpu = "G", cpu = "C", resolution = "1920x1080", avgMs = 10f, p99Ms = 20f, avgFps = 100f, lowFps1 = 50f, frames = 100, measuredSeconds = 30f, settingsSummary = "x", timestamp = "t0" };
            var b = new BenchmarkResult { id = "b", scenario = "S", runtimeKind = "Editor", gpu = "G", cpu = "C", resolution = "1920x1080", avgMs = 12f, p99Ms = 18f, avgFps = 83f, lowFps1 = 55f, frames = 100, measuredSeconds = 30f, settingsSummary = "x", timestamp = "t1" };
            Check("env equal", BenchmarkReport.EnvironmentDifferences(a, b).Length == 0);
            string cmp = BenchmarkReport.Compare(a, b);
            Check("compare shows increase", cmp.Contains("+2.00") && cmp.Contains("+20.0%"));
            Check("compare shows decrease", cmp.Contains("-2.00"));
            Check("compare n/a for unmeasured", cmp.Contains("n/a"));
            b.resolution = "1280x720";
            Check("env differs on resolution", BenchmarkReport.EnvironmentDifferences(a, b).Contains("resolution"));
            string md = BenchmarkReport.ToMarkdown(a, cmp);
            Check("markdown has scenario and tables", md.Contains("# Benchmark: S") && md.Contains("## Frame time") && md.Contains("## Comparison"));
            a.valid = false; a.invalidReason = "why";
            Check("markdown flags invalid runs", BenchmarkReport.ToMarkdown(a, null).Contains("INVALID RUN: why"));

            string json = JsonUtility.ToJson(b);
            BenchmarkResult back = JsonUtility.FromJson<BenchmarkResult>(json);
            Check("json round trip", back != null && back.id == "b" && Mathf.Approximately(back.avgMs, 12f));

            List<BenchmarkSuite> suites = BenchmarkScenarios.BuildSuites();
            Check("suites exist", suites.Count >= 8);
            var names = new HashSet<string>();
            bool unique = true, sane = true;
            BenchmarkSuite full = null;
            foreach (BenchmarkSuite suite in suites)
            {
                if (suite.name == "Full") full = suite;
                if (suite.name == "Full") continue;     // Full repeats the others on purpose
                foreach (BenchmarkScenario sc in suite.scenarios)
                {
                    if (!names.Add(sc.name)) unique = false;
                    if (sc.kind == ScenarioKind.Combat && (sc.durationSeconds < 10f || (sc.enemies < 0))) sane = false;
                    if (sc.kind == ScenarioKind.Combat && sc.shotsPerSecond <= 0f && !sc.equippedTrigger && sc.enemies > 0) sane = false;
                }
            }
            Check("scenario names are unique", unique);
            Check("scenario definitions are sane", sane);
            Check("full suite aggregates", full != null && full.scenarios.Count > 10);

            VisualPreferences min = BenchmarkScenarios.PrefsFor(PrefsVariant.PresentationMinimal);
            Check("minimal variant switches everything off", min.damageNumberMode == DamageNumberMode.Disabled && min.particleDensity == 0f && min.screenShake == 0f && min.impactIntensity == 0f);
            Check("half particles variant", Mathf.Approximately(BenchmarkScenarios.PrefsFor(PrefsVariant.ParticlesHalf).particleDensity, 0.5f));
            Check("defaults variant is the default preferences", BenchmarkScenarios.PrefsFor(PrefsVariant.Defaults).damageNumberMode == new VisualPreferences().damageNumberMode);

            bool hasEnv = false, hasRange = false, hasLoot = false;
            foreach (BenchmarkSuite suite in suites)
                if (suite.name == "Environments")
                {
                    hasEnv = true;
                    foreach (BenchmarkScenario sc in suite.scenarios) { if (sc.rangeLanes > 0) hasRange = true; if (sc.lootDropsPerSecond > 0f) hasLoot = true; }
                }
            Check("Environments suite has Range View and loot scenarios", hasEnv && hasRange && hasLoot);
            bool hasMapOff = false, hasMapCompact = false, hasMapExpanded = false, hasSpread = false, hasSpawnFx = false;
            foreach (BenchmarkSuite suite in suites)
                if (suite.name == "Environments")
                    foreach (BenchmarkScenario sc in suite.scenarios)
                    {
                        if (sc.map == MapBenchMode.Off) hasMapOff = true;
                        if (sc.map == MapBenchMode.Compact) hasMapCompact = true;
                        if (sc.map == MapBenchMode.Expanded) hasMapExpanded = true;
                        if (sc.spreadAcrossArena) hasSpread = true;
                        if (sc.spawnEffectsPerSecond > 0f) hasSpawnFx = true;
                    }
            Check("Environments suite covers the minimap (off / compact / expanded), the spread-out large arena and the spawn effects", hasMapOff && hasMapCompact && hasMapExpanded && hasSpread && hasSpawnFx);
            Check("environment-off variant zeroes environment effects", BenchmarkScenarios.PrefsFor(PrefsVariant.EnvironmentOff).environmentEffects == 0f && BenchmarkScenarios.PrefsFor(PrefsVariant.Defaults).environmentEffects > 0f);

            report = failed == 0 ? "Benchmark self-test: all " + total + " checks passed." : "Benchmark self-test: " + failed + " of " + total + " checks FAILED.\n" + sb;
            return failed == 0;
        }
    }
}
#endif
