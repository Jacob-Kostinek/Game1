#if UNITY_EDITOR || DEBUG
using System.Collections.Generic;
using System.IO;
using System.Text;
using InfinityForge.Combat;
using InfinityForge.Weapons;
using UnityEngine;

namespace InfinityForge.Presentation
{
    /// <summary>
    /// DEVELOPER TOOL (V2.6): checks preferences (defaults, clamping, JSON round trip, invalid / missing / newer files, persistence), the effect budget
    /// (cap, expiry, recycle, skip), damage combining, number formatting, the rarity style ladder, library defaults and, in Play Mode, that a throwing
    /// presentation listener cannot change a gameplay result. Runs when play starts and is included in Ctrl+F8.
    /// </summary>
    public static class PresentationSelfTest
    {
        public static bool Run(out string report)
        {
            var text = new StringBuilder();
            int passed = 0, failed = 0;
            void Check(string name, bool ok) { if (ok) passed++; else { failed++; text.AppendLine("  FAIL " + name); } }

            // ---------- preferences
            var d = new VisualPreferences();
            Check("defaults: camera zoom 1.0 (C1 unchanged)", Mathf.Approximately(d.cameraDefaultZoom, 1f));
            Check("defaults: ring 0.5 / 2.4 m", Mathf.Approximately(d.groundRingOpacity, 0.5f) && Mathf.Approximately(d.groundRingSize, 2.4f));
            Check("defaults: accessibility off", !d.reducedFlashes && !d.reducedMotion);

            var bad = new VisualPreferences { particleDensity = 7f, muzzleFlashIntensity = -3f, damageNumberSize = float.NaN, damageNumberOpacity = 0f, cameraDefaultZoom = 99f, groundRingSize = float.PositiveInfinity, damageNumberMode = (DamageNumberMode)42, version = 0 };
            bad.Clamp();
            Check("clamp: density", bad.particleDensity == 1f);
            Check("clamp: negative intensity", bad.muzzleFlashIntensity == 0f);
            Check("clamp: NaN falls back to default", Mathf.Approximately(bad.damageNumberSize, 1f));
            Check("clamp: opacity floor", Mathf.Approximately(bad.damageNumberOpacity, 0.2f));
            Check("clamp: zoom", Mathf.Approximately(bad.cameraDefaultZoom, VisualPreferences.ZoomMax));
            Check("clamp: infinity falls back", Mathf.Approximately(bad.groundRingSize, 2.4f));
            Check("clamp: invalid enum", bad.damageNumberMode == DamageNumberMode.Combined);
            Check("clamp: version set", bad.version == VisualPreferences.CurrentVersion);

            var changed = new VisualPreferences { screenShake = 0.25f, reducedMotion = true, damageNumberMode = DamageNumberMode.Minimal, groundRingOpacity = 0.9f };
            string json = JsonUtility.ToJson(changed);
            bool parsed = VisualPreferencesStore.TryParse(json, out VisualPreferences back, out string problem);
            Check("json round trip", parsed && Mathf.Approximately(back.screenShake, 0.25f) && back.reducedMotion && back.damageNumberMode == DamageNumberMode.Minimal && Mathf.Approximately(back.groundRingOpacity, 0.9f));
            Check("json: missing fields keep defaults", VisualPreferencesStore.TryParse("{\"screenShake\":0.5}", out VisualPreferences partial, out _) && Mathf.Approximately(partial.particleDensity, 1f) && Mathf.Approximately(partial.screenShake, 0.5f));
            Check("json: garbage rejected", !VisualPreferencesStore.TryParse("this is not json {", out _, out problem));
            Check("json: empty rejected", !VisualPreferencesStore.TryParse("   ", out _, out _));

            string dir = Path.Combine(Application.temporaryCachePath, "if_prefs_selftest");
            string file = Path.Combine(dir, "visual_preferences.json");
            try
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
                VisualPreferences missing = VisualPreferencesStore.LoadFrom(file, out string st1);
                Check("missing file: defaults + status", st1.Contains("no file") && Mathf.Approximately(missing.particleDensity, 1f));

                Check("save writes the file", VisualPreferencesStore.SaveTo(file, changed) && File.Exists(file));
                VisualPreferences loaded = VisualPreferencesStore.LoadFrom(file, out string st2);
                Check("persistence: values survive a reload", Mathf.Approximately(loaded.screenShake, 0.25f) && loaded.reducedMotion && st2 == "loaded");

                File.WriteAllText(file, "{ broken");
                VisualPreferences invalid = VisualPreferencesStore.LoadFrom(file, out string st3);
                Check("invalid file: defaults, broken file kept", st3.Contains("invalid") && Mathf.Approximately(invalid.screenShake, 1f) && File.Exists(file + ".invalid"));

                File.WriteAllText(file, "{\"version\":99,\"screenShake\":0.4,\"futureField\":5}");
                VisualPreferences newer = VisualPreferencesStore.LoadFrom(file, out string st4);
                Check("newer file: loaded, unknown values ignored", st4.Contains("newer") && Mathf.Approximately(newer.screenShake, 0.4f));

                File.WriteAllText(file, "{\"version\":0,\"screenShake\":0.4}");
                VisualPreferences older = VisualPreferencesStore.LoadFrom(file, out string st5);
                Check("older file: migrated", st5.Contains("migrated") && older.version == VisualPreferences.CurrentVersion);
            }
            catch (System.Exception e) { Check("preferences file tests threw: " + e.Message, false); }
            finally { try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { } }

            var r = new VisualPreferences { screenShake = 0.1f, reducedFlashes = true };
            r.ResetToDefaults();
            Check("reset to defaults", Mathf.Approximately(r.screenShake, 1f) && !r.reducedFlashes);

            // ---------- effect budget
            var b = new EffectBudget(3);
            Check("budget: free slots", b.TryBegin(0f, 1f) && b.TryBegin(0f, 1f) && b.TryBegin(0f, 1f));
            Check("budget: full -> skip while effects are young", !b.TryBegin(0.1f, 1f) && b.Skipped == 1);
            Check("budget: active count", b.ActiveCount(0.1f) == 3);
            Check("budget: oldest almost finished -> recycled", b.TryBegin(0.8f, 1f) && b.Recycled == 1);
            Check("budget: expired slots are reused", b.TryBegin(2.5f, 1f) && b.ActiveCount(2.5f) == 1);
            b.Clear();
            Check("budget: clear", b.ActiveCount(0f) == 0);
            var one = new EffectBudget(0);
            Check("budget: capacity never below 1", one.Capacity == 1);

            // ---------- damage combining (first hit is never delayed)
            var comb = new DamageCombiner();
            object numA = new object(), numB = new object();
            DamageCombiner.Entry ce;
            Check("combine: first hit has nothing to merge into (shown at once)", !comb.TryMerge(1, false, 10d, 0f, out ce));
            comb.Begin(1, false, 10d, 0f, 0.2f, numA);
            Check("combine: later hit inside the window merges", comb.TryMerge(1, false, 15d, 0.1f, out ce) && Mathf.Approximately((float)ce.total, 25f) && ce.hits == 2 && ReferenceEquals(ce.handle, numA));
            Check("combine: another target is separate", !comb.TryMerge(2, false, 5d, 0.1f, out ce));
            Check("combine: damage taken is separate", !comb.TryMerge(1, true, 3d, 0.1f, out ce));
            Check("combine: after the window a new number starts", !comb.TryMerge(1, false, 4d, 0.25f, out ce));
            comb.Begin(1, false, 4d, 0.25f, 0.2f, numB);
            Check("combine: new window merges into the new number", comb.TryMerge(1, false, 6d, 0.3f, out ce) && Mathf.Approximately((float)ce.total, 10f) && ReferenceEquals(ce.handle, numB));
            comb.Forget(numB);
            Check("combine: a removed number takes no more hits", !comb.TryMerge(1, false, 1d, 0.31f, out ce) && comb.Count == 0);
            comb.Begin(3, false, 1d, 0f, 0.2f, numA);
            comb.Prune(1f);
            Check("combine: prune drops finished windows", comb.Count == 0);
            comb.Begin(4, false, 1d, 0f, 0.2f, numA); comb.Clear();
            Check("combine: clear", comb.Count == 0);
            var tm = new DamageNumberTiming { combinedWindowSeconds = 99f, minimalWindowSeconds = -1f };
            Check("combine: window settings are clamped", Mathf.Approximately(tm.CombinedWindow, 1f) && Mathf.Approximately(tm.MinimalWindow, 0.05f));

            // ---------- number format
            Check("format 0", DamageNumberFormat.Format(0d) == "0");
            Check("format 5.55", DamageNumberFormat.Format(5.55d) == "5.5" || DamageNumberFormat.Format(5.55d) == "5.6");
            Check("format 12.4 -> 12", DamageNumberFormat.Format(12.4d) == "12");
            Check("format 12345 grouped", DamageNumberFormat.Format(12345d) == "12,345");
            Check("format 2.5M suffix", DamageNumberFormat.Format(2_500_000d) == "2.50M");
            Check("format huge does not throw", DamageNumberFormat.Format(1e40).Length > 0);

            // ---------- rarity ladder (more than colour)
            bool ladder = true;
            for (int i = 1; i < LootStyle.ByRarity.Length; i++)
            {
                LootStyle a = LootStyle.ByRarity[i - 1], c = LootStyle.ByRarity[i];
                if (c.beamHeight < a.beamHeight || c.shards < a.shards || c.rings < a.rings || c.embersPerSecond < a.embersPerSecond) ladder = false;
            }
            Check("loot: every rarity is at least as elaborate as the previous", ladder);
            Check("loot: common has no beam, shards or embers", LootStyle.For(Rarity.Common).beamHeight == 0f && LootStyle.For(Rarity.Common).shards == 0 && LootStyle.For(Rarity.Common).embersPerSecond == 0f);
            Check("loot: legendary+ clearly stronger than rare", LootStyle.For(Rarity.Legendary).beamHeight > LootStyle.For(Rarity.Rare).beamHeight * 2f && LootStyle.For(Rarity.Divine).shards >= 6);
            Check("loot: 7 styles for 7 rarities", LootStyle.ByRarity.Length == 7);

            // ---------- library defaults
            PresentationLibrary lib = PresentationLibrary.CreateDefault();
            Check("library: three weapon presentations", lib.weapons.Count == 3);
            WeaponPresentation pistol = lib.Find(null, WeaponCategory.Pistol), smg = lib.Find(null, WeaponCategory.Smg), rifle = lib.Find(null, WeaponCategory.AssaultRifle);
            Check("library: weapons are distinct", pistol != smg && smg != rifle && pistol.muzzle.flashSize != smg.muzzle.flashSize && smg.trail.time < rifle.trail.time);
            Check("library: trails short and thin", pistol.trail.time <= 0.2f && smg.trail.time <= 0.2f && rifle.trail.time <= 0.2f && pistol.trail.width <= 0.1f);
            Check("library: weapon id wins over category", lib.Find("category:Smg", WeaponCategory.Pistol) == smg);
            Check("library: limits sane", lib.limits.maxTrails > 0 && lib.limits.maxDamageNumbers > 0 && lib.limits.cullDistance > lib.limits.simplifyDistance);
            Object.DestroyImmediate(lib);

            // ---------- screen shake caps
            ScreenShake.Clear();
            var shakePrefs = new VisualPreferences();
            VisualPreferencesStore.SetForTest(shakePrefs);
            for (int i = 0; i < 500; i++) ScreenShake.AddWeapon(0.05f);
            Check("shake: continuous weapon fire stays under its cap", ScreenShake.Trauma <= ScreenShake.WeaponCap + 1e-4f);
            shakePrefs.reducedMotion = true;
            ScreenShake.Clear(); ScreenShake.AddEvent(0.5f);
            Check("shake: reduced motion disables it", ScreenShake.Trauma == 0f);
            shakePrefs.reducedMotion = false; shakePrefs.screenShake = 0f;
            ScreenShake.AddEvent(0.5f);
            Check("shake: preference 0 disables it", ScreenShake.Trauma == 0f);
            ScreenShake.Clear();
            VisualPreferencesStore.SetForTest(null);   // next access reloads the real file

            // ---------- isolation from gameplay (needs the event class only; a Damageable is a plain component)
            var go = new GameObject("PresentationSelfTest");
            go.transform.position = new Vector3(0f, -5000f, 0f);   // far off-screen: the live services must not draw numbers for this test object
            try
            {
                var dmg = go.AddComponent<Damageable>();
                dmg.Initialize(100d);
                int events = 0;
                System.Action<DamageEvent> thrower = e => { events++; throw new System.InvalidOperationException("presentation listener failure (expected in self-test)"); };
                PresentationEvents.Damage += thrower;
                try
                {
                    dmg.TakeDamage(30d);
                    dmg.TakeDamage(500d);
                }
                finally { PresentationEvents.Damage -= thrower; }
                Check("isolation: listener ran", events == 2);
                Check("isolation: a throwing listener did not change the damage result", dmg.Health.IsDead && Mathf.Approximately((float)dmg.Health.Current, 0f));

                var dmg2 = new GameObject("PresentationSelfTest2").AddComponent<Damageable>();
                dmg2.transform.position = new Vector3(0f, -5000f, 0f);
                dmg2.Initialize(100d);
                dmg2.TakeDamage(30d);
                Check("isolation: result identical with no listeners", Mathf.Approximately((float)dmg2.Health.Current, 70f));
                Object.DestroyImmediate(dmg2.gameObject);
            }
            finally { Object.DestroyImmediate(go); }

            report = failed == 0 ? "Presentation self-test: all " + passed + " checks passed."
                                 : "Presentation self-test: " + failed + " FAILED, " + passed + " passed.\n" + text;
            return failed == 0;
        }
    }
}
#endif
