#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using InfinityForge.Extended;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// UI overhaul self-test (Ctrl+F8 via the regression suite). WRITTEN, NOT YET EXECUTED by the author. The timing line is a one-off measurement printed
    /// when it is run; no figure from it is recorded anywhere as a result until the owner runs it.
    /// </summary>
    public static class UiOverhaulSelfTest
    {
        private struct Item { public int id; }

        public static bool Run(out string report)
        {
            var sb = new StringBuilder(); bool ok = true;
            ok &= T(sb, "overhaul icons exist", () =>
            {
                string[] need = { "helmet", "chestplate", "gloves", "leggings", "boots", "amulet", "ring", "pet", "trophy", "check", "timer", "horde", "survival", "restricted", "track", "lock", "star", "coin", "weapon", "shield", "target", "bosses", "arenas", "challenges", "burst", "upgrade", "level", "skills", "mining" };
                foreach (string n in need) if (!UiIcons.Has(n)) return "missing icon " + n;
                return null;
            });
            ok &= T(sb, "rarity badge never colour-only", () => { var b = UiCards.RarityBadge(3, UnityEngine.Color.cyan); return b.childCount >= 2 ? null : "badge has no text/pips"; });
            ok &= T(sb, "tracked achievements are bounded and de-duplicated", () =>
            {
                var p = UiPreferencesStore.Current; var saved = new List<string>(p.trackedAchievements ?? new List<string>());
                try
                {
                    p.trackedAchievements = new List<string>();
                    for (int i = 0; i < ExtendedPrefs.MaxTracked; i++) if (!ExtendedPrefs.Track("t" + i)) return "could not track " + i;
                    if (ExtendedPrefs.Track("overflow")) return "limit not enforced";
                    if (!ExtendedPrefs.Track("t0") || p.trackedAchievements.Count != ExtendedPrefs.MaxTracked) return "duplicate tracked";
                    ExtendedPrefs.Untrack("t0"); if (ExtendedPrefs.IsTracked("t0")) return "untrack failed";
                    return null;
                }
                finally { p.trackedAchievements = saved; UiPreferencesStore.Save(); }
            });
            ok &= T(sb, "ui preferences without tracking load as empty list", () =>
            {
                var fresh = new UiPreferences(); return fresh.trackedAchievements != null && fresh.trackedAchievements.Count == 0 && fresh.Clone().trackedAchievements != null ? null : "bad default";
            });
            ok &= T(sb, "survival challenges never show a 0 second limit", () =>
            {
                foreach (ChallengeDef d in ChallengeCatalog.All) if (d.kind == ChallengeKind.Survive && ChallengeRuntime.TargetFor(d, 0) <= 0d) return d.id + " has no target time";
                return null;
            });
            ok &= T(sb, "card grid accepts a large dataset", () =>
            {
                var items = new List<Item>(); for (int i = 0; i < 5000; i++) items.Add(new Item { id = i });
                var grid = new UiCards.CardGrid<Item>(120f, 100f, () => new VisualElement(), (c, it, idx) => { }, it => { });
                var sw = Stopwatch.StartNew(); grid.SetItems(items); sw.Stop();
                sb.AppendLine("    (measurement when run: SetItems(5000) took " + sw.ElapsedMilliseconds + " ms; not a pass criterion)");
                return null;
            });
            report = (ok ? "UI overhaul: PASS\n" : "UI overhaul: FAILED\n") + sb; return ok;
        }

        private static bool T(StringBuilder sb, string name, Func<string> test)
        {
            string err; try { err = test(); } catch (Exception e) { err = "exception " + e.GetType().Name + ": " + e.Message; }
            sb.AppendLine((err == null ? "  ok     " : "  FAILED ") + name + (err != null ? " - " + err : "")); return err == null;
        }
    }
}
#endif
