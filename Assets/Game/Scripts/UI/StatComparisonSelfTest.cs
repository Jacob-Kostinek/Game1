#if UNITY_EDITOR || DEBUG
using System;
using System.Text;
using UnityEngine;

namespace InfinityForge.UI
{
    /// <summary>
    /// DEVELOPER TOOL: checks the shared good / bad / neutral comparison used by every page: colour follows whether a
    /// change is beneficial (lower can be better), signs and percentages, and zero-safe percentages.
    /// Runs when play starts and on Ctrl+F8.
    /// </summary>
    public static class StatComparisonSelfTest
    {
        public static bool Run(out string report)
        {
            var text = new StringBuilder();
            int passed = 0, failed = 0;

            void CheckTrue(string name, bool condition)
            {
                if (condition) { passed++; return; }
                failed++;
                text.AppendLine($"  FAIL {name}");
            }

            void CheckText(string name, string actual, string expected)
            {
                if (actual == expected) { passed++; return; }
                failed++;
                text.AppendLine($"  FAIL {name}: got '{actual}', expected '{expected}'");
            }

            StatDelta up = StatComparison.Compare(10d, 15d);
            CheckTrue("higher is better: better", up.Kind == DeltaKind.Better);
            CheckTrue("percent exists", up.HasPercent && Math.Abs(up.Percent - 50d) < 1e-9);
            CheckText("up text", StatComparison.Text(up, "/s"), "+5/s  +50%");

            StatDelta down = StatComparison.Compare(20d, 5d);
            CheckTrue("lower value is worse", down.Kind == DeltaKind.Worse);
            CheckText("down text", StatComparison.Text(down), "-15  -75%");

            // Lower-is-better statistics: a smaller respawn time is GOOD (green) although the number fell.
            StatDelta respawn = StatComparison.Compare(2d, 1.5d, lowerIsBetter: true);
            CheckTrue("respawn time falling is better", respawn.Kind == DeltaKind.Better);
            CheckText("respawn text keeps the minus sign", StatComparison.Text(respawn, "s"), "-0.5s  -25%");
            StatDelta slower = StatComparison.Compare(2d, 3d, lowerIsBetter: true);
            CheckTrue("respawn time rising is worse", slower.Kind == DeltaKind.Worse);

            StatDelta same = StatComparison.Compare(7d, 7d);
            CheckTrue("equal is neutral", same.Kind == DeltaKind.Same);
            CheckText("same text", StatComparison.Text(same), "no change");
            CheckTrue("float noise is neutral", StatComparison.Compare(0.1d + 0.2d, 0.3d).Kind == DeltaKind.Same);

            StatDelta fromZero = StatComparison.Compare(0d, 4d);
            CheckTrue("from zero: no percent, no crash", !fromZero.HasPercent && fromZero.Kind == DeltaKind.Better);
            CheckText("from zero text", StatComparison.Text(fromZero, "/s"), "+4/s (from 0)");
            CheckText("from zero without note", StatComparison.Text(fromZero, "/s", null), "+4/s");
            CheckTrue("zero to zero is neutral", StatComparison.Compare(0d, 0d).Kind == DeltaKind.Same);
            CheckTrue("to zero is worse", StatComparison.Compare(5d, 0d).Kind == DeltaKind.Worse);
            CheckTrue("NaN is neutral", StatComparison.Compare(double.NaN, 1d).Kind == DeltaKind.Same);
            CheckTrue("infinity is neutral", StatComparison.Compare(1d, double.PositiveInfinity).Kind == DeltaKind.Same);

            CheckText("style class better", StatComparison.StyleClass(DeltaKind.Better), "delta--better");
            CheckText("style class worse", StatComparison.StyleClass(DeltaKind.Worse), "delta--worse");
            CheckText("style class same", StatComparison.StyleClass(DeltaKind.Same), "delta--same");

            // Readable rarity colours.
            Color dark = UiColors.Readable(new Color(0.25f, 0.25f, 0.28f, 1f));
            CheckTrue("dark colour lightened", 0.299f * dark.r + 0.587f * dark.g + 0.114f * dark.b >= 0.6f);
            Color bright = new Color(1f, 0.8f, 0.2f, 1f);
            CheckTrue("bright colour unchanged", UiColors.Readable(bright) == bright);
            CheckTrue("alpha kept", Math.Abs(UiColors.Readable(new Color(0.1f, 0.1f, 0.1f, 0.5f)).a - 0.5f) < 1e-6f);

            report = failed == 0
                ? $"Stat comparison self-test: all {passed} checks passed."
                : $"Stat comparison self-test: {passed} passed, {failed} failed.\n{text}";
            return failed == 0;
        }
    }
}
#endif
