#if UNITY_EDITOR || DEBUG
using System.Text;
using UnityEngine;

namespace InfinityForge.UI
{
    /// <summary>DEVELOPER TOOL: checks the pure parts of the interface preferences (clamping, scale maths, parsing, defaults). Written without being able to run it.</summary>
    public static class UiLayoutSelfTest
    {
        public static bool Run(out string report)
        {
            var sb = new StringBuilder();
            int passed = 0, failed = 0;
            void True(string name, bool ok) { if (ok) { passed++; return; } failed++; sb.AppendLine("  FAIL " + name); }

            var d = new UiPreferences();
            True("default scale is 100 and default density is Compact", d.scalePercent == 100 && d.Density == UiDensity.Compact);
            var odd = new UiPreferences { scalePercent = 93, density = 9 }; odd.Clamp();
            True("odd scale snaps to an option (93 -> 90)", odd.scalePercent == 90);
            True("density clamps into range", odd.Density == UiDensity.Comfortable);
            var low = new UiPreferences { scalePercent = -5, density = -3 }; low.Clamp();
            True("negative values snap to the smallest option / Compact", low.scalePercent == 75 && low.Density == UiDensity.Compact);
            bool all = true; foreach (int s in UiPreferences.ScaleOptions) { var p = new UiPreferences { scalePercent = s }; p.Clamp(); if (p.scalePercent != s) all = false; }
            True("every scale option is stable under Clamp", all);
            Vector2Int r100 = UiPreferences.ReferenceResolutionFor(new Vector2Int(1920, 1080), 100), r150 = UiPreferences.ReferenceResolutionFor(new Vector2Int(1920, 1080), 150), r75 = UiPreferences.ReferenceResolutionFor(new Vector2Int(1920, 1080), 75);
            True("100% keeps the reference resolution", r100.x == 1920 && r100.y == 1080);
            True("150% makes the reference smaller (everything larger)", r150.x == 1280 && r150.y == 720);
            True("75% makes the reference larger (everything smaller)", r75.x == 2560 && r75.y == 1440);
            True("density classes are distinct", UiPreferences.DensityClass(UiDensity.Compact) != UiPreferences.DensityClass(UiDensity.Standard) && UiPreferences.DensityClass(UiDensity.Standard) != UiPreferences.DensityClass(UiDensity.Comfortable));
            True("empty json is rejected", !UiPreferencesStore.TryParse("", out _, out _));
            True("valid json round trips", UiPreferencesStore.TryParse(JsonUtility.ToJson(new UiPreferences { scalePercent = 125, density = 1 }), out UiPreferences back, out _) && back.scalePercent == 125 && back.Density == UiDensity.Standard);
            True("hand-edited scale in a file is snapped", UiPreferencesStore.TryParse("{\"scalePercent\":101,\"density\":1}", out UiPreferences snapped, out _) && snapped.scalePercent == 100);

            report = $"UI layout: {failed} FAILED, {passed} passed" + (failed > 0 ? "\n" + sb : "");
            return failed == 0;
        }
    }
}
#endif
