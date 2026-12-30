#if UNITY_EDITOR || DEBUG
using System.Text;
using InfinityForge.Automation;
using InfinityForge.Weapons;

namespace InfinityForge.Benchmarks
{
    /// <summary>Runs every self-test in the project in one call (V2.7). Used by Ctrl+F8, by Play start and by the benchmark's Regression scenario.</summary>
    public static class RegressionSuite
    {
        public static void Run(out string report, out bool allPassed)
        {
            var sb = new StringBuilder();
            bool all = true;
            all &= Add(sb, "Projectile collision", ProjectileCollisionSelfTest.Run(out string a), a);
            all &= Add(sb, "Production", ProductionSelfTest.Run(out string b), b);
            all &= Add(sb, "Shooting range", ShootingRangeSelfTest.Run(out string c), c);
            all &= Add(sb, "Save migration", InfinityForge.Saving.SaveMigrationSelfTest.Run(out string d), d);
            all &= Add(sb, "Robot weapons", RobotWeaponSelfTest.Run(out string e), e);
            all &= Add(sb, "Range income", RangeProductionSelfTest.Run(out string f), f);
            all &= Add(sb, "Offline production", OfflineProductionSelfTest.Run(out string g), g);
            all &= Add(sb, "Range projection", RangeProjectionSelfTest.Run(out string h), h);
            all &= Add(sb, "Facility upgrades", FacilityUpgradesSelfTest.Run(out string i), i);
            all &= Add(sb, "Stat comparison", InfinityForge.UI.StatComparisonSelfTest.Run(out string j), j);
            all &= Add(sb, "Range view", InfinityForge.RangeView.RangeViewSelfTest.Run(out string k), k);
            all &= Add(sb, "Presentation", InfinityForge.Presentation.PresentationSelfTest.Run(out string l), l);
            all &= Add(sb, "Benchmark tools", BenchmarkSelfTest.Run(out string m), m);
            all &= Add(sb, "UI (V3)", InfinityForge.UI.UiSelfTest.Run(out string n), n);
            all &= Add(sb, "Weapon visuals (V4/V5)", InfinityForge.Weapons.WeaponVisualsSelfTest.Run(out string o), o);
            all &= Add(sb, "Environments (V6-V8)", InfinityForge.EnvironmentKit.EnvironmentSelfTest.Run(out string p), p);
            all &= Add(sb, "Audio (V6-V8)", InfinityForge.Audio.AudioSelfTest.Run(out string q), q);
            all &= Add(sb, "Map (V6-V8 revision)", InfinityForge.Maps.MapSelfTest.Run(out string mp), mp);
            all &= Add(sb, "Spawning (V6-V8 revision)", InfinityForge.Enemies.SpawnSelfTest.Run(out string sp), sp);
            all &= Add(sb, "UI layout (density)", InfinityForge.UI.UiLayoutSelfTest.Run(out string ul), ul);
            all &= Add(sb, "World (Phase 8)", InfinityForge.World.WorldSelfTest.Run(out string wd), wd);
            all &= Add(sb, "Progression (Phase 7)", InfinityForge.Progression.ProgressionSelfTest.Run(out string pg), pg);
            all &= Add(sb, "Industry (Phase 9)", InfinityForge.Industry.IndustrySelfTest.Run(out string ind), ind);
            all &= Add(sb, "Extended progression (Phase 10)", InfinityForge.Extended.ExtendedSelfTest.Run(out string ex), ex);
            all &= Add(sb, "UI overhaul", InfinityForge.UI.UiOverhaulSelfTest.Run(out string uo), uo);
            all &= Add(sb, "Phase 11 world, controls and statistics", InfinityForge.World.Phase11SelfTest.Run(out string p11), p11);
            sb.Insert(0, all ? "REGRESSION: all self-tests passed\n" : "REGRESSION: FAILURES\n");
            report = sb.ToString();
            allPassed = all;
        }

        private static bool Add(StringBuilder sb, string name, bool ok, string text)
        {
            sb.Append(ok ? "PASS " : "FAIL ").Append(name).Append(": ").Append(ok ? FirstLine(text) : text).Append('\n');
            return ok;
        }

        private static string FirstLine(string t)
        {
            if (string.IsNullOrEmpty(t)) return "";
            int i = t.IndexOf('\n');
            return i < 0 ? t : t.Substring(0, i);
        }
    }
}
#endif
