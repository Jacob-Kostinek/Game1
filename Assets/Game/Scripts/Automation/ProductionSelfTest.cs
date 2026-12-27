#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using System.Text;

namespace InfinityForge.Automation
{
    /// <summary>
    /// DEVELOPER TOOL: checks the production calculator against values worked out by hand (and cross-checked
    /// with an independent reference implementation). It runs once when play starts and on Ctrl+F8.
    /// Add a case here whenever the formula gains a mechanic (reload, critical hits, ...).
    /// </summary>
    public static class ProductionSelfTest
    {
        public static bool Run(out string report)
        {
            var text = new StringBuilder();
            int passed = 0, failed = 0;

            void Check(string name, double actual, double expected, double tolerance = 1e-6)
            {
                if (Math.Abs(actual - expected) <= tolerance) { passed++; return; }
                failed++;
                text.AppendLine($"  FAIL {name}: got {actual}, expected {expected}");
            }

            void CheckTrue(string name, bool condition)
            {
                if (condition) { passed++; return; }
                failed++;
                text.AppendLine($"  FAIL {name}");
            }

            List<TargetDefinition> defaults = TargetDefinition.DefaultTargets();
            TargetDefinition paper = defaults[0], wooden = defaults[1], steel = defaults[2];

            // 1. Exact kill: 10 damage x 5 hits = 50. Cycle 5/4 + 2 = 3.25 s, 2 money.
            ProductionResult r = ProductionCalculator.Calculate(10, 4, 1, paper);
            Check("exact: hits", r.HitsToKill, 5);
            Check("exact: overkill", r.OverkillDamage, 0);
            Check("exact: seconds to kill", r.SecondsToKill, 1.25);
            Check("exact: cycle", r.CycleSeconds, 3.25);
            Check("exact: money/s", r.MoneyPerSecond, 2d / 3.25);
            Check("exact: money/hour", r.MoneyPerHour, 2d / 3.25 * 3600d);

            // 2. Whole shots and overkill: 9 damage needs 6 hits (54) against 50 health, 4 wasted.
            r = ProductionCalculator.Calculate(9, 4, 1, paper);
            Check("overkill: hits", r.HitsToKill, 6);
            Check("overkill: wasted damage", r.OverkillDamage, 4);
            Check("overkill: wasted fraction", r.OverkillFraction, 4d / 54d);
            Check("overkill: cycle", r.CycleSeconds, 3.5);
            Check("overkill: money/s", r.MoneyPerSecond, 2d / 3.5);

            // 3. Accuracy 50% doubles the shots fired: 5 hits = 10 shots, 2.5 s, cycle 4.5 s.
            r = ProductionCalculator.Calculate(10, 4, 0.5, paper);
            Check("accuracy: shots fired", r.ExpectedShotsPerKill, 10);
            Check("accuracy: seconds to kill", r.SecondsToKill, 2.5);
            Check("accuracy: money/s", r.MoneyPerSecond, 2d / 4.5);

            // 4. Floating point guard: 1.1 / 0.1 is 11.000000000000002 but must still be 11 hits.
            r = ProductionCalculator.Calculate(0.1, 1, 1, 1.1, 1, 0);
            Check("float guard: hits", r.HitsToKill, 11);

            // 5. One-shot kill: 2000 damage vs 1000 health wastes half of the damage.
            r = ProductionCalculator.Calculate(2000, 4, 1, steel);
            Check("one shot: hits", r.HitsToKill, 1);
            Check("one shot: overkill", r.OverkillDamage, 1000);
            Check("one shot: wasted fraction", r.OverkillFraction, 0.5);
            Check("one shot: cycle", r.CycleSeconds, 5.25);
            Check("one shot: money/s", r.MoneyPerSecond, 100d / 5.25);

            // 6. Whole shot cliff around the target's health (1000).
            Check("cliff 499", ProductionCalculator.Calculate(499, 4, 1, steel).HitsToKill, 3);
            Check("cliff 500", ProductionCalculator.Calculate(500, 4, 1, steel).HitsToKill, 2);
            Check("cliff 501", ProductionCalculator.Calculate(501, 4, 1, steel).HitsToKill, 2);

            // 7. Modifiers: +50% damage, +100% fire rate, +100% reward, -50% respawn on the first case.
            //    15 damage -> 4 hits (overkill 10), 8 shots/s -> 0.5 s, respawn 1 s, cycle 1.5 s, reward 4.
            var modifiers = new ProductionModifiers(damageBonus: 0.5, fireRateBonus: 1.0, rewardBonus: 1.0, respawnReduction: 0.5);
            r = ProductionCalculator.Calculate(10, 4, 1, paper, modifiers);
            Check("modifiers: hits", r.HitsToKill, 4);
            Check("modifiers: overkill", r.OverkillDamage, 10);
            Check("modifiers: cycle", r.CycleSeconds, 1.5);
            Check("modifiers: money/s", r.MoneyPerSecond, 4d / 1.5);

            // 8. Accuracy bonus is added and capped at 100%.
            r = ProductionCalculator.Calculate(10, 4, 0.95, paper, new ProductionModifiers(accuracyBonus: 0.1));
            Check("accuracy cap", r.EffectiveAccuracy, 1.0);
            Check("accuracy cap: shots fired", r.ExpectedShotsPerKill, 5);

            // 9. Nothing to produce.
            CheckTrue("invalid: no damage", !ProductionCalculator.Calculate(0, 4, 1, paper).IsValid);
            CheckTrue("invalid: no fire rate", !ProductionCalculator.Calculate(10, 0, 1, paper).IsValid);
            CheckTrue("invalid: no accuracy", !ProductionCalculator.Calculate(10, 4, 0, paper).IsValid);
            CheckTrue("invalid: no health", !ProductionCalculator.Calculate(10, 4, 1, 0, 2, 2).IsValid);
            CheckTrue("invalid: no target", !ProductionCalculator.Calculate(10, 4, 1, null).IsValid);
            Check("invalid: money/s", ProductionCalculator.Calculate(0, 4, 1, paper).MoneyPerSecond, 0);
            CheckTrue("default modifiers change nothing", Math.Abs(default(ProductionModifiers).DamageMultiplier - 1d) < 1e-12);

            // 10. Online and offline use the same rate: money over time adds up exactly.
            r = ProductionCalculator.Calculate(10, 4, 1, paper);
            Check("time: additive", r.MoneyOver(10) + r.MoneyOver(20), r.MoneyOver(30));
            Check("time: one hour", r.MoneyOver(3600), r.MoneyPerHour);
            Check("time: negative", r.MoneyOver(-5), 0);

            // 11. Ranking with the preliminary targets (damage 10, 4 shots/s, 60% accuracy).
            //     Money/s: steel 2.142857, wooden 1.118012, paper 0.489796, trap 0.214286.
            var trap = new TargetDefinition { id = "trap", health = 1000, reward = 10, respawnSeconds = 5, unlockCost = 0 };
            var all = new List<TargetDefinition> { paper, wooden, steel, trap };
            List<TargetEvaluation> ranking = TargetRanking.Rank(all, 10, 4, 0.6);
            CheckTrue("ranking: order", ranking.Count == 4 && ranking[0].Target == steel && ranking[1].Target == wooden
                                        && ranking[2].Target == paper && ranking[3].Target == trap);
            Check("ranking: best money/s", ranking[0].Result.MoneyPerSecond, 100d / (100d / 0.6 / 4d + 5d));

            // 12. The best target depends on the weapon (artificial targets, to prove the ranking can reorder).
            var small = new TargetDefinition { id = "small", health = 100, reward = 10, respawnSeconds = 1 };
            var big = new TargetDefinition { id = "big", health = 10000, reward = 500, respawnSeconds = 20 };
            var pair = new List<TargetDefinition> { small, big };
            Check("weak weapon prefers the small target", TargetRanking.Rank(pair, 1, 1, 1)[0].Target == small ? 1 : 0, 1);
            Check("strong weapon prefers the big target", TargetRanking.Rank(pair, 1000, 10, 1)[0].Target == big ? 1 : 0, 1);

            text.Insert(0, $"Production self-test: {passed} passed, {failed} failed.\n");
            report = text.ToString().TrimEnd();
            return failed == 0;
        }
    }
}
#endif
